using UnityEngine;
using UnityEngine.UI;

namespace Script.Enemy
{
    public class FloatingHealthBar : MonoBehaviour
    {
        [SerializeField] private Slider slider;
        [SerializeField] private new Camera camera;

        private void Awake()
        {
            if (camera == null)
            {
                camera = Camera.main;
            }
        }

        public void UpdateHealthBar(float currentValue, float maxValue)
        {
            if (slider != null)
            {
                slider.value = maxValue > 0f ? currentValue / maxValue : 0f;
            }
        }

        private void LateUpdate()
        {
            if (camera != null)
            {
                transform.rotation = camera.transform.rotation;
            }
        }
    }
}
