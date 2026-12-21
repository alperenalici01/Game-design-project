using UnityEngine;
using TMPro;

public class WaveSpawner : MonoBehaviour
{
    // what to copy, where copies appear, where they patrol
    [SerializeField] private Enemy enemyPrefab;
    [SerializeField] private Transform[] gates;
    [SerializeField] private Transform[] patrolPoints;

    // the difficulty curve: one row per wave
    [SerializeField] private Wave[] waves;

    // the warning: a line on the HUD and a sound
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private AudioClip warnSound;

    private AudioSource speaker;
    private float clock; // seconds since the round began
    private int next;    // the next wave to send: 0 = the first

    void Start()
    {
        speaker = GetComponent<AudioSource>();
        waveText.text = ""; // no wave yet
    }

    void Update()
    {
        clock += Time.deltaTime;
        if (next >= waves.Length) return;              // every wave is out
        if (clock < waves[next].startTime) return;     // not yet

        SpawnWave(waves[next]);
        next++;

        // tell the player: which wave, of how many
        waveText.text = "Wave " + next + "/" + waves.Length;
        speaker.PlayOneShot(warnSound);
    }

    // count enemies, each at the next gate in turn
    void SpawnWave(Wave wave)
    {
        for (int i = 0; i < wave.count; i++)
        {
            // gate 0, 1, 2, 0, 1, 2 ... round and round
            Transform gate = gates[i % gates.Length];
            Enemy enemy = Instantiate(enemyPrefab, gate.position, gate.rotation);
            enemy.Setup(patrolPoints, wave.speed);
        }
    }
}