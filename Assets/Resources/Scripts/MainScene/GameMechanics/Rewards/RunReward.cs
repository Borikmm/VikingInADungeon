using UnityEngine;

public sealed class RunReward : BaseReward
{
    private System.Action _apply;

    public static RunReward Create(string title, string detail, string art, Color tint, System.Action action)
    {
        var card = CreateInstance<RunReward>();
        card._name = title;
        card._description = detail;
        card._cardColor = tint;
        card._sprite = title switch
        {
            "Берсерк" => SagaArt.Viking(HeroPath.Berserker),
            "Страж" => SagaArt.Viking(HeroPath.Guardian),
            "Метатель" => SagaArt.Viking(HeroPath.Thrower),
            "Снайпер" => SagaArt.Item(4),
            "Следопыт" => SagaArt.Actor(1),
            "Рывок" => SagaArt.Action(0),
            "Заточка" => SagaArt.Item(3),
            _ => SagaArt.Item(art switch
            {
                "HealReward" => 8,
                "Viking/Tank/BerserkTank1" => 5,
                _ => 3
            })
        };
        card._apply = action;
        return card;
    }

    public override void Action()
    {
        _apply();
    }
}
