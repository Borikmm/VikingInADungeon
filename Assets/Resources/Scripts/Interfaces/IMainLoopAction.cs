using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

/// <summary>
/// Говорит о том, что этот обьект должен что то сделать в следующую итерацию главного цикла игры
/// </summary>
public interface IMainLoopAction
{
    public UniTask Action();
}

