namespace Tempest
{
    public sealed partial class Station
    {
        int sheet;
        void BuildIndex()
        {
            buildingLayer=Index;
            for(int i=0;i<10;i++)KeyAt(menu,150+i,(i%5-2)*192,i<5?53:-93,179,128,"",25);
            KeyAt(menu,160,-321,175,300,75,"01 – 10",26);
            KeyAt(menu,161,0,175,300,75,"11 – 20",26);
            KeyAt(menu,162,321,175,300,75,"21 – 30",26);
        }
        void UpdateIndex()
        {
            pageHead.text="Atlas     /     "+trial.Sim.Profile.Count+" z 30";
            for(int i=0;i<10;i++)ChangeLabel(150+i,Forecast.Events[sheet*10+i]);
            footer.text="Tyrkysové jevy už znáš. Vyber jev pro podrobnosti.";
        }
    }
}
