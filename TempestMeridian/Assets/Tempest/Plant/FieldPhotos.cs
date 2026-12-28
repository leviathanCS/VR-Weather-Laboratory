using UnityEngine;

namespace Tempest
{
    public sealed partial class Station
    {
        // Only these two scene subtrees are visible to the district relay. Neither
        // the eye camera, its canvases, the controller models nor the tablet are used.
        const int DistrictLayer=27;
        CityView feedCity;
        bool weatherInFeed;

        static void IncludeInFeed(Transform node)
        {
            node.gameObject.layer=DistrictLayer;
            for(int i=0;i<node.childCount;i++)IncludeInFeed(node.GetChild(i));
        }

        void PrepareDistrictFeed()
        {
            if(!weatherInFeed&&weather)
            {
                IncludeInFeed(weather.transform);
                weatherInFeed=true;
            }
            if(city&&feedCity!=city)
            {
                IncludeInFeed(city.transform);
                feedCity=city;
            }
        }

    }
}
