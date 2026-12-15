using TMPro;
using UnityEngine;

namespace Script.ManagerGame
{
    // Number that pops up over an enemy when it is hit, rises and fades out. Spawned by EnemyRecieveDamage.
    public class DamageNumber : MonoBehaviour
    {
        private const float Lifetime = 0.8f;
        private const float RiseSpeed = 1.5f;

        private static Material outlinedMaterial;

        private TextMeshPro text;
        private float age;

        // big: the wave slash's stacked hits (x4 and up), shown larger and red.
        // crit: a critical hit, orange with "CRIT!" above the number.
        public static void Spawn(Vector3 position, float damage, bool big, bool crit)
        {
            GameObject number = new GameObject("DamageNumber");
            number.transform.position = position + new Vector3(Random.Range(-0.3f, 0.3f), 0.3f, 0f);

            TextMeshPro text = number.AddComponent<TextMeshPro>();
            text.text = (crit ? "<size=55%>CRIT!</size>\n" : "") + Mathf.RoundToInt(damage);
            // 10 font size = 1 world unit; the camera shows 16 units in height.
            text.fontSize = (big ? 7f : 5f) + (crit ? 1.5f : 0f);
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Bottom;
            text.rectTransform.sizeDelta = new Vector2(4f, 2f);
            text.rectTransform.pivot = new Vector2(0.5f, 0f); // grows upwards: "CRIT!" goes above the number
            text.color = crit ? new Color(1f, 0.55f, 0.1f) : big ? new Color(1f, 0.3f, 0.2f) : new Color(1f, 0.9f, 0.35f);

            // One shared outlined material: per-number outlines would leak a material instance on every hit.
            if (outlinedMaterial == null)
            {
                outlinedMaterial = new Material(text.fontSharedMaterial) { hideFlags = HideFlags.DontUnloadUnusedAsset };
                outlinedMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
                outlinedMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.25f);
                outlinedMaterial.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
            }
            text.fontSharedMaterial = outlinedMaterial;

            // Topmost sorting layer, so no sprite covers it.
            SortingLayer[] layers = SortingLayer.layers;
            text.sortingLayerID = layers[layers.Length - 1].id;
            text.sortingOrder = 1000;

            number.AddComponent<DamageNumber>().text = text;
        }

        private void Update()
        {
            age += Time.deltaTime;
            transform.position += Vector3.up * (RiseSpeed * Time.deltaTime);
            text.alpha = 1f - Mathf.Clamp01((age - Lifetime * 0.5f) / (Lifetime * 0.5f)); // fade over the second half
            if (age >= Lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
