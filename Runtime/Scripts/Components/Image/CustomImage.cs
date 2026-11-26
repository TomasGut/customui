using UnityEngine;
using UnityEngine.UI;

namespace CustomUI.Components
{
    public class CustomImage : Image
    {
#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            
            SetAspect();
        }
#endif

        protected override void Awake()
        {
            base.Awake();
            
            if (!Application.isPlaying)
                return;
            
            base.material = Instantiate(base.materialForRendering);
        }

        protected override void Start()
        {
            base.Start();
            SetAspect();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();

            SetAspect();
        }

        private void SetAspect()
        {
            base.materialForRendering.SetFloat("_ObjectAspect", base.rectTransform.rect.width / base.rectTransform.rect.height);
        }
    }
}
