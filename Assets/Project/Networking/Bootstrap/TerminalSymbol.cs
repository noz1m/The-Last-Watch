using UnityEngine;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap
{
    // Line art in a 24-unit square. One mesh per icon, shared untextured UI material.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class TerminalSymbol : MaskableGraphic
    {
        internal static void Add(Transform parent, int index, float x, float y, float size)
        {
            var rect = OperationsUi.Rect(parent,"⟦terminalSymbol.symbol⟧",Vector2.up,new Vector2(x,-y),new Vector2(size,size));
            var icon = rect.gameObject.AddComponent<TerminalSymbol>();
            icon.raycastTarget = false;
            icon.color = OperationsUi.Accent;
            icon.symbol = index;
        }

        private int symbol;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float scale = rectTransform.rect.width / 24;
            void Line(float x,float y,float u,float v)
            {
                var a = new Vector2(x,-y)*scale;
                var b = new Vector2(u,-v)*scale;
                var normal = Vector2.Perpendicular((b-a).normalized)*(.92f*scale);
                int first = mesh.currentVertCount;
                mesh.AddVert(a-normal,color,Vector2.zero);
                mesh.AddVert(a+normal,color,Vector2.zero);
                mesh.AddVert(b+normal,color,Vector2.zero);
                mesh.AddVert(b-normal,color,Vector2.zero);
                mesh.AddTriangle(first,first+1,first+2);
                mesh.AddTriangle(first,first+2,first+3);
            }
            void Ring(float x,float y,float radius)
            {
                for(int j=0;j<24;j++)
                {
                    float t = j*Mathf.PI/12, end = (j+1)*Mathf.PI/12;
                    Line(x+radius*Mathf.Cos(t),y+radius*Mathf.Sin(t),x+radius*Mathf.Cos(end),y+radius*Mathf.Sin(end));
                }
            }
            switch(symbol)
            {
                case 0:
                    Line(2,6,9,3); Line(9,3,15,6); Line(15,6,22,3);
                    Line(2,21,9,18); Line(9,18,15,21); Line(15,21,22,18);
                    Line(2,5,2,22); Line(9,3,9,18); Line(15,6,15,21); Line(22,2,22,19);
                    break;
                case 1:
                    Line(5,2,5,22); Line(5,3,20,3); Line(5,21,20,21); Line(19,3,19,21);
                    Line(8,8,16,8); Line(8,12,16,12); Line(8,16,13,16);
                    break;
                case 2:
                    Ring(11,10,6); Line(11,16,11,21); Line(5,21,17,21);
                    Line(18,5,21,2); Line(19,10,23,10); Line(18,15,21,18);
                    break;
                case 3:
                    Ring(9,8,4); Ring(18,9,3); Line(2,21,3,16); Line(3,16,9,14);
                    Line(9,14,15,16); Line(15,16,16,21); Line(17,15,21,16); Line(21,16,22,21);
                    break;
                case 4:
                    Ring(12,12,10); Line(12,5,12,12); Line(12,12,17,15);
                    break;
                case 5:
                    Line(2,9,2,15); Line(2,9,7,9); Line(2,15,7,15);
                    Line(7,9,14,3); Line(7,15,14,21); Line(14,3,14,21);
                    Line(17,9,17,15); Line(20,6,22,12); Line(22,12,20,18);
                    break;
                case 6:
                case 7:
                case 8:
                    Ring(12,12,9); Ring(12,12,3);
                    if (symbol==7) { Ring(12,12,6); Line(12,12,21,3); }
                    else if (symbol==8) { Line(12,0,12,6); Line(12,18,12,24); Line(0,12,6,12); Line(18,12,24,12); }
                    break;
                case 9:
                    Ring(12,12,10); Line(12,6,12,14); Line(12,16,12,18);
                    break;
                case 10:
                    Line(14,2,5,14); Line(5,14,12,14); Line(12,14,10,22);
                    Line(10,22,20,9); Line(20,9,13,9); Line(13,9,14,2);
                    break;
                case 11:
                    Line(3,13,12,5); Line(12,5,21,13); Line(3,20,12,12); Line(12,12,21,20);
                    break;
            }
        }
    }
}
