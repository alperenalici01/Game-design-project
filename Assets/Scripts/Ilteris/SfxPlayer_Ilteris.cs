using UnityEngine;

// Week 10 - Level_Ilteris icin tum ses efektlerini tek yerden calar.
// GameManager objesine ekle. LevelManager'dan tek satirla cagrilir:
//   SfxPlayer_Ilteris.Instance.PlayPickup();
public class SfxPlayer_Ilteris : MonoBehaviour
{
    public static SfxPlayer_Ilteris Instance;

    [SerializeField] AudioSource source;   // Play On Awake KAPALI, Spatial Blend 0 (2D)

    [Header("Clips (W10_Sounds)")]
    [SerializeField] AudioClip pickup;
    [SerializeField] AudioClip hit;
    [SerializeField] AudioClip deliver;
    [SerializeField] AudioClip jump;

    [Header("Feel")]
    [SerializeField, Range(0f, 0.3f)] float pitchJitter = 0.08f; // ayni ses tekrar edince sikmasin

    void Awake()
    {
        Instance = this;
        if (source == null) source = GetComponent<AudioSource>();
    }

    public void PlayPickup()  { Play(pickup, true); }
    public void PlayHit()     { Play(hit, false); }
    public void PlayDeliver() { Play(deliver, false); }
    public void PlayJump()    { Play(jump, true); }

    void Play(AudioClip clip, bool jitter)
    {
        if (clip == null || source == null) return;
        source.pitch = jitter ? 1f + Random.Range(-pitchJitter, pitchJitter) : 1f;
        source.PlayOneShot(clip);   // ust uste calabilir, birbirini kesmez
    }
}
