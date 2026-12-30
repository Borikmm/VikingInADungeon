'use strict';
// Assemble a reviewable patch outside Assets. git apply --check does not install it.
const {text,root,output,fs,path}=require('../sources.cjs');
const assert=require('node:assert/strict'),cp=require('node:child_process');
const folder='Assets/Resources/Scripts/MainScene/Entitys/Enemys/Boss/Motion/';
const temp=path.join(root,'Logs/BossMotion');
fs.mkdirSync(temp,{recursive:true});
const work=fs.mkdtempSync(path.join(temp,'FX03-'));
for(const name of ['before','after'])fs.mkdirSync(path.join(work,name,folder),{recursive:true});
function save(side,name,src){
 fs.writeFileSync(path.join(work,side,folder,name+'.cs'),src);
}
function revise(name,fn){
 let code=text(path.join(root,folder+name+'.cs'));
 save('before',name,code);
 fn((old,replacement)=>{
   assert(code.split(old).length===2,'Review '+name+'.cs anchor '+old);
   code=code.replace(old,()=>replacement);
 });
 save('after',name,code);
}
save('after','BossClock',text('Swift/Unity/BossClock.cs.txt'));
save('after','BossAtlas.Blend',text('Swift/Unity/BossAtlas.Blend.cs.txt'));
save('after','BossMotion.Blade',text('Swift/Fire/Blade.cs.txt'));
revise('BossAtlas',put=>{
 put('internal sealed class BossAtlas','internal sealed partial class BossAtlas');
 put('internal readonly struct Layer','internal readonly partial struct Layer');
});
revise('BossBatch',put=>put('internal sealed class BossBatch','internal sealed partial class BossBatch'));
revise('BossMotion',put=>{
 put('        _elapsed = 0;',`        var pace = BossClock.For(clip, IsIce, IsLord);
        float actionSeconds = 0f;
        _elapsed = 0;`);
 put('            _elapsed = Mathf.Min(_shot.Duration, _elapsed + Time.deltaTime);',`            actionSeconds += Time.deltaTime;
            _elapsed = pace.Source(actionSeconds, _shot.Duration);
            // Shot.Contact is the difference of two authored float constants.
            if (_elapsed < _shot.Contact && _shot.Contact - _elapsed < .000001f)
                _elapsed = _shot.Contact;`);
 put(`        _prepared += Time.deltaTime;
        if (_action == null && (int)(_clock * 30) != previous) Render();`,
 `        if (_action != null) return;
        bool rising = false;
        if (_warning != null)
        {
            var held = Sequence(_warning);
            rising = _prepared < held.Hold - held.Start;
            if (rising)
                _prepared += Time.deltaTime * BossClock.For(_warning, IsIce, IsLord).PrepareRate;
        }
        if (rising || (int)(_clock * 30) != previous) Render();`);
});
revise('BossPose',put=>{
 put('Vector2 Lunge(int id, float time)','Vector2 Lunge(int id, in BossAtlas.Pose sampled)');
 put('var pose = _atlas.Frame(id, time)[0];','var pose = sampled[0];');
 put('        float recoil =',`        var pose = _atlas.SamplePose(id, time);
        float recoil =`);
 put(' + Lunge(id, time);',' + Lunge(id, in pose);');
 put(`        foreach (var bone in _atlas.Frame(id, time))
        {`,`        for (int i = 0; i < pose.Count; i++)
        {
            var bone = pose[i];`);
});
revise('BossEffects',put=>{
 put(`        foreach (var layer in _atlas.Frame(id, t))
            if (layer.Art.Name == key) return new Vector2(_flip * layer.X, layer.Y) + _body.Origin;`,
 `        var pose = _atlas.SamplePose(id, t);
        for (int i = 0; i < pose.Count; i++)
        {
            var layer = pose[i];
            if (layer.Art.Name == key) return new Vector2(_flip * layer.X, layer.Y) + _body.Origin;
        }`);
 put('float angle = -22 * (t - .66f) * _flip;',
     'float angle = (-.5404f - 6 * Mathf.PI * ((t - .66f) / .94f)) * _flip;');
 put('_front.Draw(IsIce ? "IceArc" : "FireArc", Chest + _lunge, age + .21f, flip: -_flip);','BladeTrail();');
 put('_front.Draw("FuryArc", Chest + _lunge, age + .29f, flip: -_flip);','BladeTrail();');
 put('_front.Draw("Fire/AxeArc", Chest + new Vector2(0, -13), age + .32f, flip: _flip);','BladeTrail();');
});
revise('FireHall',put=>{
 put('float age = _clock - _change;',`float age = (_clock - _change) * (1.04f / .71f);`);
 put('Smooth((_clock - _victory - .43f) / 1.44f)','Smooth(((_clock - _victory) * (1.94f / 1.42f) - .43f) / 1.44f)');
});
const diff=cp.spawnSync('git',['-c','core.autocrlf=false','diff','--no-index','--no-prefix','--text','before','after'],
 {cwd:work,encoding:'utf8',windowsHide:true});
assert.equal(diff.status,1,diff.stderr);
const patch=path.join(output,'Update.patch');
fs.writeFileSync(patch,diff.stdout);
cp.execFileSync('git',['apply','--check',patch],{cwd:root,windowsHide:true,stdio:'inherit'});
console.log('Verified patch only, no game changes.',patch);
console.log(work);
