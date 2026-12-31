'use strict';
// Materialize a small allocation-free struct instead of reading Timing.json in Unity.
const {spec}=require('../clock.js'),fs=require('node:fs'),path=require('node:path');
const f=x=>Number(x.toFixed(6))+'f';
const rows=Object.entries(spec).map(([name,[hold,...parts]])=>{
   const args=[hold?hold[0]/hold[1]:1,...parts.flat()].map(f);
   if(parts.length>4)throw Error('Increase segment limit');
   // Fit the exported echo (680 ms) and phase II jump (1350 ms) to the same
   // playback duration as their longer variants. Keep phase I's shorter recovery.
   if(name==='echo')args[1]='finish > 0f ? finish : '+args[1];
   if(name==='jump')args[3]='finish > 1.3f ? finish - '+args[1]+' : '+args[3];
   return '            "'+name+'" => new BossClock('+args.join(', ')+'),';
}).join('\n');
const code=`// FX-03. Generated from Swift/clock.js with Unity/clock.cjs.
// Runtime time is measured only during an action. Source time drives everything
// that uses the original Shot markers, including sound, travel and recovery.
internal readonly struct BossClock
{
    internal readonly float PrepareRate;
    private readonly float _a, _ta, _b, _tb, _c, _tc, _d, _td;

    private BossClock(float rate, float a, float ta, float b = 0, float tb = 0,
        float c = 0, float tc = 0, float d = 0, float td = 0)
    {
        PrepareRate = rate;
        _a = a; _ta = ta;
        _b = b; _tb = tb;
        _c = c; _tc = tc;
        _d = d; _td = td;
    }

    internal static BossClock For(string move, bool ice, bool lord, float finish = 0f)
    {
        if (move == "chase") move = "jump";
        if (move == "wave" && ice) move = "iceWave";
        if (move == "phase" && lord) move = "lordPhase";
        if (move == "death" && lord) move = "lordDeath";
        if (move == "death" && ice) move = "iceDeath";
        return move switch
        {
${rows}
            _ => new BossClock(1f, 1f, 1f)
        };
    }

    // Do not lose time at a breakpoint, even if a single Update spans the whole attack.
    internal float Source(float seconds, float finish)
    {
        float t = seconds;
        if (t <= 0f) return 0f;
        float src = 0f;
        if (!Pass(ref t, ref src, _a, _ta) &&
            !Pass(ref t, ref src, _b, _tb) &&
            !Pass(ref t, ref src, _c, _tc) &&
            !Pass(ref t, ref src, _d, _td)) src += t;
        return src >= finish - 0.000001f ? finish : src;
    }

    private static bool Pass(ref float t, ref float src, float span, float duration)
    {
        if (duration <= 0f) return false;
        if (t < duration)
        {
            src += span * (t / duration);
            return true;
        }
        t -= duration;
        src += span;
        return false;
    }
}
`;
const runtime='../../../../../Assets/Resources/Scripts/MainScene/Entitys/Enemys/Boss/Motion/BossClock.cs';
for(const file of ['BossClock.cs.txt',runtime]){
   const dest=path.join(__dirname,file);
   if(process.argv.includes('--check'))require('node:assert/strict').equal(fs.readFileSync(dest,'utf8').replace(/\r\n/g,'\n'),code);
   else fs.writeFileSync(dest,code);
}
