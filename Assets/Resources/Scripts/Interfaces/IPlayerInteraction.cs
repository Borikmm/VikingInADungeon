using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

/// <summary>
/// Интерфейс говорит, что с этим обьектом может взаимодействовать игрок
/// </summary>
public interface IPlayerInteraction
{
    /// <summary>
    /// Что сделать когда игрок пытается сходить на этот обьект
    /// </summary>
    public void Interact();
}

