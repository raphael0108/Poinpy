ANIMATION STRIPS – mỗi file = 1 hành động, các frame VUÔNG cùng cỡ nối liền theo hàng ngang.
Tên file: <Clip>_Strip_<số frame>f_<cạnh ô>px.png  (ví dụ ENM_Slime_Idle_Strip_4f_48px.png)

Import Unity:
  Texture Type = Sprite (2D and UI), Sprite Mode = Multiple, Filter Mode = Point (no filter),
  Compression = None, Mip Maps = Off, PPU theo UNITY_IMPORT_GUIDE.txt.
  Sprite Editor -> Slice -> Grid By Cell Size: X = Y = <cạnh ô>, Offset = 0, Padding = 0,
  Pivot = cột 'pivot' trong Strips_Manifest.csv.
  Chọn hết sprite con -> kéo vào Scene -> lưu Animation Clip; Samples = cột 'fps'.
Frame lẻ gốc (*_F##.png) vẫn giữ nguyên trong các thư mục cũ.
