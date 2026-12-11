using UnityEngine;

namespace Poinpy.Core
{
    public class UnityPrefs : IPrefs
    {
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);
        public int GetInt(string key, int defaultValue) => PlayerPrefs.GetInt(key, defaultValue);
        public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
        public void Flush() => PlayerPrefs.Save();
    }
}
