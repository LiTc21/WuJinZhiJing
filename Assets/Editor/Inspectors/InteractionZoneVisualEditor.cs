using UnityEditor;
using UnityEngine;

namespace PixelDemo.EditorTools
{
    /// <summary>
    /// 开发工具：在 InteractionZoneVisual 的 Inspector 里直接看 / 改触发区尺寸。
    /// 改这里等价于改那个 BoxCollider2D（会进 Undo，可以 Ctrl+Z）。
    /// </summary>
    [CustomEditor(typeof(InteractionZoneVisual))]
    public class InteractionZoneVisualEditor : Editor
    {
        const float Ppu = 16f;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            InteractionZoneVisual visual = (InteractionZoneVisual)target;
            BoxCollider2D box = Resolve(visual);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("触发区（= BoxCollider2D）", EditorStyles.boldLabel);

            if (box == null)
            {
                EditorGUILayout.HelpBox("没找到 BoxCollider2D：先给这个物体加一个勾了 Is Trigger 的 BoxCollider2D。", MessageType.Warning);
                return;
            }

            EditorGUI.BeginChangeCheck();
            Vector2 size = EditorGUILayout.Vector2Field("Size (单位)", box.size);
            Vector2 offset = EditorGUILayout.Vector2Field("Offset (单位)", box.offset);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(box, "修改交互触发区");
                box.size = new Vector2(Mathf.Max(0.01f, size.x), Mathf.Max(0.01f, size.y));
                box.offset = offset;
                EditorUtility.SetDirty(box);
                SceneView.RepaintAll();
            }

            EditorGUILayout.LabelField("像素尺寸", (box.size.x * Ppu).ToString("0") + " x " + (box.size.y * Ppu).ToString("0") + " px");
            EditorGUILayout.LabelField("世界尺寸", box.size.x.ToString("0.00") + "  x  " + box.size.y.ToString("0.00"));
            EditorGUILayout.LabelField("是否 Trigger", box.isTrigger ? "是" : "否（改这里不会改这个勾）");
            EditorGUILayout.LabelField("当前显示中", visual.IsShowing ? "是" : "否");

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("选中这个 Collider"))
                {
                    Selection.activeObject = box;
                }

                bool show = visual.showInPlayMode;
                string label = show ? "Play 时显示：开" : "Play 时显示：关";
                if (GUILayout.Button(label))
                {
                    Undo.RecordObject(visual, "切换 Play 时显示交互范围");
                    visual.showInPlayMode = !show;
                    EditorUtility.SetDirty(visual);
                }
            }

            if (!visual.showInPlayMode)
            {
                EditorGUILayout.HelpBox(
                    "正常运行游戏时这个框是隐藏的。开发者查看方式：\n" +
                    "· Play 中按 F1 临时打开 / 关闭\n" +
                    "· 菜单 Tools / Pixel Demo / 开发工具 / 显示交互范围（开发模式）\n" +
                    "· 或者把上面的 Play 时显示 打开",
                    MessageType.Info);
            }
        }

        static BoxCollider2D Resolve(InteractionZoneVisual visual)
        {
            BoxCollider2D box = visual.zone as BoxCollider2D;
            if (box != null) return box;

            Collider2D[] all = visual.GetComponents<Collider2D>();
            for (int i = 0; i < all.Length; i++)
            {
                BoxCollider2D candidate = all[i] as BoxCollider2D;
                if (candidate != null && candidate.isTrigger) return candidate;
            }

            return visual.GetComponent<BoxCollider2D>();
        }
    }
}
