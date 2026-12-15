using UnityEngine;

// Música de fondo de Neon Spite. Elige la pista según la pantalla o la sala y hace fundidos entre ellas:
//   menú principal -> "menu" · distrito -> "distrito" · sala inversa con cuenta -> "inversa" · club y entrenamiento -> "refugio".
// Las pistas están en Resources/Music. Si falta alguna, esa parte queda en silencio.
[DisallowMultipleComponent]
public sealed class MusicPlayer : MonoBehaviour
{
    public enum Track { None, Menu, District, Rest, Inverse }

    private const float FadeSeconds = 1.1f;
    private const float PausedLevel = .35f;   // con la pausa o un diálogo abierto, la música baja
    private const float DeadLevel = .25f;
    private static readonly string[] Paths = { null, "Music/menu", "Music/distrito", "Music/refugio", "Music/inversa" };

    private static MusicPlayer instance;
    private static float preview = -1f;

    private readonly AudioClip[] clips = new AudioClip[Paths.Length];
    private readonly float[] resumeAt = new float[Paths.Length];
    private readonly AudioSource[] sources = new AudioSource[2];
    private readonly float[] gains = new float[2];
    private int active;
    private Track current = Track.None;
    private float duck = 1f;
    private NeonSpiteGame game;

    public static Track Current => instance != null ? instance.current : Track.None;

    // Mientras se arrastra el control de volumen en Configuración, se escucha el valor sin aplicarlo aún.
    public static void PreviewVolume(float value) => preview = Mathf.Clamp01(value);
    public static void EndPreview() => preview = -1f;

    private void Awake()
    {
        instance = this;
        game = GetComponent<NeonSpiteGame>();
        if (game == null) game = FindAnyObjectByType<NeonSpiteGame>();
        for (int i = 0; i < sources.Length; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            source.priority = 0;
            source.volume = 0f;
            sources[i] = source;
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        preview = -1f;
    }

    private void Update()
    {
        Track wanted = Choose();
        if (wanted != current) SwitchTo(wanted);

        // Fundido: la fuente activa sube, la otra baja. Tiempo sin escala para que funcione en pausa.
        float step = Time.unscaledDeltaTime / FadeSeconds;
        for (int i = 0; i < sources.Length; i++)
        {
            float target = i == active && current != Track.None ? 1f : 0f;
            gains[i] = Mathf.MoveTowards(gains[i], target, step);
            if (gains[i] <= 0f && sources[i].isPlaying && i != active) sources[i].Stop();
        }

        float wantedDuck = 1f;
        if (game != null && game.Health != null && game.Health.IsDead) wantedDuck = DeadLevel;
        else if (game != null && !game.InMainMenu && (game.IsPaused || game.IsModalOpen)) wantedDuck = PausedLevel;
        duck = Mathf.MoveTowards(duck, wantedDuck, Time.unscaledDeltaTime * 1.5f);

        float volume = preview >= 0f ? preview : GameSettings.Current != null ? GameSettings.Current.music : .7f;
        for (int i = 0; i < sources.Length; i++)
            sources[i].volume = gains[i] * duck * volume;
    }

    private Track Choose()
    {
        if (game == null || game.Menus == null) return Track.None;
        if (game.InMainMenu) return Track.Menu;
        if (game.CurrentRoom == RoomKind.Procedural)
        {
            DistrictRuntime district = game.District;
            return district != null && district.InverseTimeLeft >= 0f ? Track.Inverse : Track.District;
        }
        return Track.Rest;
    }

    private void SwitchTo(Track next)
    {
        AudioSource old = sources[active];
        // Distrito e inversa se retoman donde quedaron; así entrar y salir de una sala inversa no reinicia el tema.
        if (current != Track.None && old.clip != null && old.isPlaying)
            resumeAt[(int)current] = old.time;
        current = next;
        if (next == Track.None) return;

        AudioClip clip = Clip(next);
        if (clip == null) return;
        active = 1 - active;
        AudioSource source = sources[active];
        source.Stop();
        source.clip = clip;
        float start = next == Track.District || next == Track.Inverse ? resumeAt[(int)next] : 0f;
        source.time = start > 0f && start < clip.length ? start : 0f;
        gains[active] = 0f;
        source.Play();
    }

    private AudioClip Clip(Track track)
    {
        int index = (int)track;
        if (clips[index] == null && Paths[index] != null)
            clips[index] = Resources.Load<AudioClip>(Paths[index]);
        return clips[index];
    }
}
