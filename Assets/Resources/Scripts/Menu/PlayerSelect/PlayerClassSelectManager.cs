
using System.Collections.Generic;
using UnityEngine;

public class PlayerClassSelectManager : MonoBehaviour
{

    [SerializeField] List<PlayerClassCard> _playerCards;

    private string _startNameCard = "Viking";
    private PlayerClassCard _cardNow;


    private readonly List<PlayerClassCard> _available = new();

    public void Init()
    {
        _available.Clear();
        foreach (var card in _playerCards)
        {
            if (card.CanSelect())
            {
                _available.Add(card);
            }
            card.gameObject.SetActive(card.Name == _startNameCard);
            if (card.Name == _startNameCard)
            {
                _cardNow = card;
            }
        }
        BootStrap.GameInfoManager.PlayerClassNow = PlayerClasses.viking;
    }

    public bool MoreOneClass()
    {
        return _available.Count > 1;
    }

    public void ChangeClass(string direction)
    {
        if (!MoreOneClass())
        {
            return;
        }
        int delta = direction == "left" ? -1 : 1;
        int next = (_available.IndexOf(_cardNow) + delta + _available.Count) % _available.Count;
        _cardNow.gameObject.SetActive(false);
        _cardNow = _available[next];
        _cardNow.gameObject.SetActive(true);
    }
}
