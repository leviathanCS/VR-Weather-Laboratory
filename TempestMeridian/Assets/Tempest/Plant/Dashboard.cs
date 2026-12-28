using UnityEngine;
using UnityEngine.UI;

namespace Tempest
{
    public sealed partial class Station
    {
        int sheet,printedSheet=-1,printedDiscoveries;
        RectTransform thumbnails;
        RawImage weatherPreview;
        readonly RawImage[] prints=new RawImage[10];
        readonly RectTransform[] discovered=new RectTransform[10];

        // Four columns, eight rows, in the same permanent order as Forecast.Events.
        // Leave a gutter so mipmaps never blend in the neighbouring scene.
        static Rect WeatherUv(int i)=>new Rect((i%4*512+12)/2048f,1-(i/4*256+252)/2048f,
            488/2048f,248/2048f);

        void BuildIndex()
        {
            buildingLayer=Index;
            for(int i=0;i<10;i++)
            {
                float y=i<5?53:-93;
                var text=KeyAt(menu,150+i,(i%5-2)*192,y,179,128,"",23);
                text.rectTransform.anchoredPosition+=Vector2.down*44;
                text.rectTransform.sizeDelta=new Vector2(169,36);
                text.resizeTextMaxSize=24;
            }
            KeyAt(menu,160,-321,175,300,75,"01 – 10",26);
            KeyAt(menu,161,0,175,300,75,"11 – 20",26);
            KeyAt(menu,162,321,175,300,75,"21 – 30",26);

            var art=Resources.Load<Texture2D>("WeatherGuide");
            RawImage Print(Transform parent,float x,float y,float w,float h)
            {
                var image=Block(parent,x,y,w,h).gameObject.AddComponent<RawImage>();
                image.raycastTarget=false;
                image.texture=art;
                return image;
            }
            thumbnails=Block(menu,0,0,960,360);
            for(int i=0;i<prints.Length;i++)
                prints[i]=Print(thumbnails,(i%5-2)*192,(i<5?53:-93)+15,164,84);
            // Give discoveries a silhouette as well as a colour change.
            for(int i=0;i<prints.Length;i++)
            {
                var pin=Block(thumbnails,(i%5-2)*192+61,(i<5?53:-93)+36,32,32);
                Fill(pin,0,0,32,32,Ink);
                Fill(pin,-5,-3,11,4,Mint).transform.localRotation=Quaternion.Euler(0,0,-45);
                Fill(pin,4,0,19,4,Mint).transform.localRotation=Quaternion.Euler(0,0,48);
                discovered[i]=pin;
            }
            weatherPreview=Print(menu,-248,94,452,230);
        }
        void ShowIllustrations()
        {
            if(thumbnails.gameObject.activeSelf!=(page==Index))thumbnails.gameObject.SetActive(page==Index);
            weatherPreview.enabled=page==2;
            if(page==2)weatherPreview.uvRect=WeatherUv(recipe);
            if(page!=Index)printedSheet=-1;
        }
        void UpdateIndex()
        {
            if(printedSheet==sheet && printedDiscoveries==career.Found && pageHead.text.Length>0)return;
            printedSheet=sheet;
            printedDiscoveries=career.Found;
            pageHead.text="Atlas počasí     /     "+trial.Sim.Profile.Count+" z 30";
            for(int i=0;i<prints.Length;i++)
            {
                int entry=sheet*10+i;
                ChangeLabel(150+i,Forecast.Events[entry]);
                prints[i].uvRect=WeatherUv(entry);
                bool known=Forecast.Has(career.Found,entry);
                if(discovered[i].gameObject.activeSelf!=known)discovered[i].gameObject.SetActive(known);
            }
            footer.text="Vyber obrázek a prohlédni si jev.";
        }
    }
}
