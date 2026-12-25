using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine.Tilemaps;
#endif


namespace Game.WeaponHandling.FlameThrowingManagement
{
#if UNITY_EDITOR
    [CustomPropertyDrawer(typeof(TileFlameCatchData))]
    public class TileFlameCatchDataDrawer : PropertyDrawer
    {
        private const float PreviewSize = 48.0f;
        private const float Padding = 6.0f;

        private static readonly string[] FieldNames =
        {
        "originalTile", "burntTile", "flameMaterial", "burnTime", "maxFirePercent", "burnCurve"
    };

        private static float LineHeight => EditorGUIUtility.singleLineHeight;
        private static float Spacing => EditorGUIUtility.standardVerticalSpacing;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            if (!property.isExpanded)
            {
                return LineHeight;
            }

            float fieldsHeight = FieldNames.Length * (LineHeight + Spacing);
            float previewsHeight = 2.0f * (PreviewSize + LineHeight) + Spacing;

            return LineHeight + Spacing + Mathf.Max(fieldsHeight, previewsHeight);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);

            SerializedProperty originalTile = property.FindPropertyRelative("originalTile");
            SerializedProperty burntTile = property.FindPropertyRelative("burntTile");

            // Header shows the tile names, so collapsed elements are still easy to identify
            Object original = originalTile.objectReferenceValue;
            Object burnt = burntTile.objectReferenceValue;
            string title = $"{(original ? original.name : "None")} → {(burnt ? burnt.name : "None")}";

            Rect headerRect = new Rect(position.x, position.y, position.width, LineHeight);
            property.isExpanded = EditorGUI.Foldout(headerRect, property.isExpanded, title, true);

            if (property.isExpanded)
            {
                float top = headerRect.yMax + Spacing;

                DrawPreview(new Rect(position.x, top, PreviewSize, PreviewSize), original as TileBase, "Original");
                DrawPreview(new Rect(position.x, top + PreviewSize + LineHeight + Spacing, PreviewSize, PreviewSize), burnt as TileBase, "Burnt");

                float fieldsX = position.x + PreviewSize + Padding * 2.0f;
                Rect fieldRect = new Rect(fieldsX, top, position.xMax - fieldsX, LineHeight);

                float oldLabelWidth = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = Mathf.Min(115.0f, fieldRect.width * 0.45f);

                foreach (string fieldName in FieldNames)
                {
                    EditorGUI.PropertyField(fieldRect, property.FindPropertyRelative(fieldName));
                    fieldRect.y += LineHeight + Spacing;
                }

                EditorGUIUtility.labelWidth = oldLabelWidth;
            }

            EditorGUI.EndProperty();
        }

        private static void DrawPreview(Rect rect, TileBase tile, string caption)
        {
            GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);

            Rect captionRect = new Rect(rect.x, rect.yMax, rect.width, LineHeight);
            GUI.Label(captionRect, caption, EditorStyles.centeredGreyMiniLabel);

            if (tile == null)
            {
                GUI.Label(rect, "None", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            Rect inner = new Rect(rect.x + 2.0f, rect.y + 2.0f, rect.width - 4.0f, rect.height - 4.0f);
            Sprite sprite = GetSprite(tile);
            bool isTightPacked = sprite != null && sprite.packed && sprite.packingMode == SpritePackingMode.Tight;

            if (sprite != null && !isTightPacked)
            {
                DrawSprite(inner, sprite, tile is Tile basicTile ? basicTile.color : Color.white);
                return;
            }

            // Fallback for custom tiles without an accessible sprite
            Texture preview = AssetPreview.GetAssetPreview(tile);
            if (preview == null)
            {
                preview = AssetPreview.GetMiniThumbnail(tile);
            }

            GUI.DrawTexture(inner, preview, ScaleMode.ScaleToFit);
        }

        private static Sprite GetSprite(TileBase tile)
        {
            if (tile is Tile basicTile)
            {
                return basicTile.sprite;
            }

            // Rule Tiles store their preview sprite in m_DefaultSprite
            using SerializedObject serializedTile = new SerializedObject(tile);
            SerializedProperty defaultSprite = serializedTile.FindProperty("m_DefaultSprite");

            return defaultSprite?.objectReferenceValue as Sprite;
        }

        private static void DrawSprite(Rect rect, Sprite sprite, Color tint)
        {
            Texture2D texture = sprite.texture;
            Rect source = sprite.textureRect;
            Rect texCoords = new Rect(source.x / texture.width, source.y / texture.height,
                                      source.width / texture.width, source.height / texture.height);

            // Keep the sprite's aspect ratio
            float scale = Mathf.Min(rect.width / source.width, rect.height / source.height);
            Vector2 size = new Vector2(source.width, source.height) * scale;
            Rect drawRect = new Rect(rect.center - size * 0.5f, size);

            Color oldColor = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(drawRect, texture, texCoords);
            GUI.color = oldColor;
        }
    }
#endif
}
