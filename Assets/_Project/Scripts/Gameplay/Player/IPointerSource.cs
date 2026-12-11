using System.Collections.Generic;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Nguồn input của <see cref="PlayerLauncher"/>. Mặc định <see cref="LegacyPointerSource"/> (Input Manager);
    /// test/tutorial bot gán nguồn giả lập.
    /// </summary>
    public interface IPointerSource
    {
        /// <summary>Gọi mỗi frame: thêm vào <paramref name="buffer"/> các mẫu con trỏ của frame này; trả số mẫu thêm.</summary>
        int GetSamples(List<PointerSample> buffer);

        /// <summary>Phím Dậm (S / mũi tên xuống / chuột phải) vừa được nhấn trong frame này.</summary>
        bool DivePressed { get; }
    }
}
