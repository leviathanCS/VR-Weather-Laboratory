using UnityEngine;
using UnityEngine.UI;

namespace Tempest
{
    public sealed partial class Station
    {
        void Header(string title,float width=750)
        {
            pageHead.alignment=TextAnchor.MiddleLeft;
            pageHead.rectTransform.sizeDelta=new Vector2(width,75);
            pageHead.rectTransform.anchoredPosition=new Vector2(-476+width*.5f,290);
            pageHead.text=title;
        }
    }
}
