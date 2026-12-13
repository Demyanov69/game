namespace EchoIslands
{
    public sealed class WardPad : LandingPad
    {
        public override void Land(FirstPersonController runner)
        {
            runner.GrantShield();
            LevelFlow.Instance.Notify("Щит на 10 секунд. Защитит от одного удара.", 2.2f);
        }
    }
}
