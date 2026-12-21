using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class UiTriangle : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            vh.AddVert(new Vector3(r.xMin, r.yMin), color, Vector2.zero);
            vh.AddVert(new Vector3(r.center.x, r.yMax), color, new Vector2(0.5f, 1f));
            vh.AddVert(new Vector3(r.xMax, r.yMin), color, Vector2.right);
            vh.AddTriangle(0, 1, 2);
        }
    }
}
