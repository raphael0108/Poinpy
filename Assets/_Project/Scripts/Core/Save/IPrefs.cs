namespace Poinpy.Core
{
    public interface IPrefs
    {
        bool HasKey(string key);
        int GetInt(string key, int defaultValue);
        void SetInt(string key, int value);
        void Flush();
    }
}
