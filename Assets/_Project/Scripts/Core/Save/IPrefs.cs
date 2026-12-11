namespace Poinpy.Core
{
    /// <summary>Lớp mỏng quanh PlayerPrefs để test được (FTUE_Completed và dữ liệu legacy).</summary>
    public interface IPrefs
    {
        bool HasKey(string key);
        int GetInt(string key, int defaultValue);
        void SetInt(string key, int value);
        void Flush();
    }
}
