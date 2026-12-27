using UnityEngine;
using TMPro;

namespace MertcanW11
{
    public class WaveSpawner : MonoBehaviour
    {
        // what to copy, where copies appear, where they patrol
        [SerializeField] private GameObject enemyPrefab;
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

            if (enemyPrefab == null || enemyPrefab.GetComponent<MertcanCoinEnemy>() == null)
            {
                Debug.LogError("Mertcan dalga yöneticisi: MertcanCoinEnemy içeren muhafız prefabı bağlanmalı.", this);
                enabled = false;
            }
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

        // Her düşman için bağlı kapılardan rastgele biri seçilir.
        void SpawnWave(Wave wave)
        {
            for (int i = 0; i < wave.count; i++)
            {
                // Aynı kapı art arda seçilebilir.
                Transform gate = gates[Random.Range(0, gates.Length)];
                GameObject enemyObject = Instantiate(enemyPrefab, gate.position, gate.rotation);
                MertcanCoinEnemy enemy = enemyObject.GetComponent<MertcanCoinEnemy>();
                enemy.Setup(patrolPoints, wave.speed);
            }
        }
    }
}
