using UnityEngine;
using TMPro;

// Week 11 - the wave spawner for Level_Tunahan.
// The rule is the one from the shared WaveSpawner: the waves are rows of Wave.cs
// and they go off one by one, on the HUD and with a sound. Level_Tunahan has
// two enemy kinds (turtles and bees), so every spawn takes the next prefab in
// turn instead of copying the same one all the time.
public class WaveSpawner_Tunahan : MonoBehaviour
{
    // what to copy, where copies appear, where they patrol
    [SerializeField] private Enemy[] enemyPrefabs;     // turtle, bee, turtle ...
    [SerializeField] private Transform[] gates;        // Gate_1 ... Gate_3
    [SerializeField] private Transform[] patrolPoints; // the shared patrol loop

    // the difficulty curve: one row per wave
    [SerializeField] private Wave[] waves;

    // the warning: a line on the HUD and a sound
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private AudioClip warnSound;

    private AudioSource speaker;
    private float clock; // seconds since the round began
    private int next;    // the next wave to send: 0 = the first
    private int spawned; // how many enemies the waves have sent so far

    void Start()
    {
        speaker = GetComponent<AudioSource>();
        if (waveText != null) waveText.text = ""; // no wave yet
    }

    void Update()
    {
        clock += Time.deltaTime;
        if (waves == null || next >= waves.Length) return; // every wave is out
        if (clock < waves[next].startTime) return;          // not yet

        SpawnWave(waves[next]);
        next++;

        // tell the player: which wave, of how many
        if (waveText != null) waveText.text = "Wave " + next + "/" + waves.Length;
        if (speaker != null && warnSound != null) speaker.PlayOneShot(warnSound);
    }

    // count enemies, each at the next gate in turn
    void SpawnWave(Wave wave)
    {
        if (enemyPrefabs == null || enemyPrefabs.Length == 0) return;
        if (gates == null || gates.Length == 0) return;

        for (int i = 0; i < wave.count; i++)
        {
            // gate 0, 1, 2, 0, 1, 2 ... round and round, wave after wave
            Transform gate = gates[spawned % gates.Length];
            // turtle, bee, turtle, bee ... so the waves bring both kinds
            Enemy prefab = enemyPrefabs[spawned % enemyPrefabs.Length];

            Enemy enemy = Instantiate(prefab, gate.position, gate.rotation, transform);
            enemy.Setup(patrolPoints, wave.speed);
            spawned++;
        }
    }
}
