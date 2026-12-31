#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$source = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../../../../../Assets/Resources/Scripts/MainScene/Entitys/Enemys/Boss/Motion/BossClock.cs'))
$test = @'
public static class ClockProbe
{
    static int checks;
    public static void Check(string id, bool ice, bool lord, float finish, float contact,
                             float endTime, float hitTime, float hold, float windup)
    {
        var clock = BossClock.For(id, ice, lord, finish);
        if (System.Math.Abs(clock.Source(hitTime,finish) - contact) > .00001f ||
            System.Math.Abs(clock.Source(endTime,finish) - finish) > .00001f ||
            System.Math.Abs(clock.PrepareRate * windup - hold) > .00001f)
            throw new System.Exception("Marker " + id);
        // Include times that cross both the contact marker and the end in one Update.
        foreach (float dt in new float[] { 1f/30, 1f/60, 1f/90, 1f/120, .121f, 4f })
        {
            float now = 0f, last = -1f;
            int hits = 0;
            for (int tick = 0; tick < 500; tick++)
            {
                float s = clock.Source(now,finish);
                if (s < last || s > finish) throw new System.Exception("Invalid time " + id);
                if (last < contact && s >= contact) hits++;
                if (s >= finish) break;
                last = s;
                now += dt;
            }
            if (hits != 1 || now > endTime + dt + .00001f)
                throw new System.Exception("Missed or repeated contact " + id);
            checks++;
        }
    }
    public static int Run()
    {
        checks=0;
        Check("melee",false,false,1.21f,.62f,.68f,.34f,0,0);
        Check("melee",true,false,1.21f,.62f,.68f,.34f,0,0);
        Check("shield",false,false,1.16f,.32f,.59f,.16f,.72f,.36f);
        Check("fury",false,false,1.19f,.31f,.63f,.18f,.77f,.40f);
        Check("throw",false,false,1.76f,.86f,.96f,.47f,0,0);
        Check("shard",true,false,1.54f,.95f,.83f,.50f,0,0);
        Check("ram",true,false,.84f,.61f,.49f,.35f,.72f,.36f);
        Check("wave",true,false,1.36f,.85f,.76f,.49f,.72f,.36f);
        Check("strip",false,true,.98f,.29f,.635f,.15f,.44f,.33f);
        Check("jump",false,true,1.36f,.64f,.735f,.345f,.62f,.345f);
        Check("jump",false,true,1.35f,.64f,.735f,.345f,.62f,.345f);
        Check("chase",false,true,1.06f,.64f,.5725f,.345f,.62f,.345f);
        Check("wave",false,true,1.59f,.88f,.86f,.475f,.46f,.285f);
        Check("rays",false,true,.72f,0,.385f,0,.36f,.22f);
        Check("echo",false,true,.72f,0,.385f,0,.18f,.12f);
        Check("echo",false,true,.68f,0,.385f,0,.18f,.12f);
        Check("phase",false,true,1.14f,.10f,.775f,.065f,0,0);
        Check("phase",true,false,.49f,.07f,.31f,.05f,0,0);
        Check("split",false,true,1.20f,1.20f,.80f,.80f,0,0);
        Check("spent",false,true,.74f,0,.44f,0,0,0);
        Check("death",false,true,1.94f,0,1.42f,0,0,0);
        Check("death",true,false,1.12f,0,.70f,0,0,0);
        Check("death",false,false,.83f,0,.51f,0,0,0);
        Check("step",false,false,.34f,.29f,.215f,.175f,0,0);
        Check("rock",true,false,.64f,0,.385f,0,0,0);
        Check("break",false,false,.56f,0,.35f,0,0,0);
        Check("block",true,false,.22f,0,.145f,0,0,0);
        Check("hurt",false,true,.22f,0,.145f,0,0,0);
        Check("unknown",false,false,.22f,0,.22f,0,0,0);
        return checks;
    }
}
'@
Add-Type -TypeDefinition ($source + [Environment]::NewLine + $test)
Write-Output ("Timing cases passed: " + [ClockProbe]::Run())
