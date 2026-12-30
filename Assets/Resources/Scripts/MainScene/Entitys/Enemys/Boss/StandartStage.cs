using Cysharp.Threading.Tasks;

public class StandartStage : StageBoss
{
    public override UniTask Action() => Boss.Ordinary();
}
