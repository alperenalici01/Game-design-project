

namespace MertcanW11
{
    // one row of the difficulty curve: when, how many, how fast
    [System.Serializable]
    public class Wave
    {
        public float startTime = 10f; // seconds into the round
        public int count = 1;         // enemies in this wave
        public float speed = 3f;      // how fast they walk, m/s
    }
}
