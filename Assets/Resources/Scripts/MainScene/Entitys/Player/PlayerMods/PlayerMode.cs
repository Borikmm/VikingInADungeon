using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;


public abstract class PlayerMode
{

    protected Map _map;
    protected Player _thisPlayer;
    protected PlayerModel _model;

    public PlayerMode(Map map, Player thisplayer, PlayerModel model)
    {
        _map = map;
        _thisPlayer = thisplayer;
        _model = model;
    }

    /// <summary>
    /// Что делать когда игрок нажал на зеленую клетку уже в режиме текужего мода
    /// </summary>
    public abstract UniTask ModeAction(MapCell cell);

    /// <summary>
    /// Метод который перекрашивает поле и показывает доступные варианты для нажатия
    /// </summary>
    public abstract void ModeSeeCells();



    public abstract void InfinityAction();
}

