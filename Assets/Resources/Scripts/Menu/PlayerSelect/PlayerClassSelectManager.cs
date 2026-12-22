
using System.Collections.Generic;
using UnityEngine;

public class PlayerClassSelectManager : MonoBehaviour
{

    [SerializeField] List<PlayerClassCard> _playerCards;

    private string _startNameCard = "Viking";
    private PlayerClassCard _cardNow;


    public void Init()
    {
        var length = _playerCards.Count;
        for (int i = 0; i < length; i++)
        {
            var card = _playerCards[i];

            if (!card.IsAccess)
            {
                _playerCards.RemoveAt(i);
                length--;
                card.gameObject.SetActive(false);
                continue;
            }

            if (card.Name != _startNameCard)
            {
                card.gameObject.SetActive(false);
            }
            else
            {
                _cardNow = card;
            }
        }
    }


    public bool MoreOneClass()
    {
        return _playerCards.Count > 1;
    }

    public void ChangeClass(string direction)
    {
        int indexNewCard = 0;
        var indexNowCard = _playerCards.IndexOf(_cardNow);
        PlayerClassCard newCard = null;



        if (direction == "left")
        {
            try
            {
                indexNewCard = indexNowCard - 1;
                newCard = _playerCards[indexNewCard];

            }
            catch
            {
                indexNewCard = _playerCards.Count - 1;
                newCard = _playerCards[indexNewCard];
            }

        }
        else if (direction == "right")
        {
            try
            {
                indexNewCard = indexNowCard + 1;
                newCard = _playerCards[indexNewCard];
            }
            catch
            {
                indexNewCard = 0;
                newCard = _playerCards[indexNewCard];
            }
        }
        _cardNow.gameObject.SetActive(false);

        newCard.gameObject.SetActive(true);

        _cardNow = newCard;
    }

}

