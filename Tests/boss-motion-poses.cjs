'use strict';
// FX-03 coordinate and binary conversion shared by both exporters. No filesystem writes.
function poses(index, north, lord, read) {
    const actors=read('Kit/Actors/manifest');
    const fire=read('Fire/Kit/Actors/manifest');
    const clips=[];
    const file=i=>('0'+i).slice(-2);
    for(const n of [1,2,4,6,7,8,12,15,18]){
        const rows=north[n-1];
        const name=actors.clips[n-1].boss;
        const layers=actors.rigs[name].layers;
        const frames=rows.map(({bossRoot:[a,b,c,d,x,y],opacity,boss},i)=>{
            // Resolve world motion from the live path. Retain the wind-up and impact recoil.
            let dx=x-rows[0].bossRoot[4],dy=y-rows[0].bossRoot[5];
            if(n===12 && i>=43){
                const k=Math.min(1,(i-43)/19);
                dx=(1-k)*(rows[43].bossRoot[4]-rows[0].bossRoot[4]);
                dy=(1-k)*(rows[43].bossRoot[5]-rows[0].bossRoot[5]);
            }
            if(n===18){dx=x-rows[126].bossRoot[4];dy=y-rows[126].bossRoot[5];}
            const result=[];
            for(const [j,m] of boss.entries()){
                if(!m)continue;
                const [u,v,w,h,l,t,len=0]=m;
                result.push([index.get(name+'/'+layers[j].key), a*u+c*v,b*u+d*v,a*w+c*h,b*w+d*h,
                    dx+a*l+c*t,16+dy+b*l+d*t,opacity,len,1]);
            }
            return result;
        });
        clips.push([n,frames]);
    }
    for(const n of [1,2,3,4,6,7,8,9,10,12,13]){
        const {samples}=read('Fire/Kit/Timeline/'+file(n));
        const rows=lord[n-1];
        const frames=rows.map((r,i)=>{
            const [b,,bp,,twin,face]=samples[i];
            const result=[];
            for(const [j,a,u,c,d,x,y,alpha,len,role] of r){
                if(![1,2,3,6,7].includes(role))continue;
                let [ox,oy]=b;
                if(role===2) ox=bp[0];
                if(role===3 && twin){
                    // The Crown is a real second enemy after the split. Remove the demo slot.
                    ox=twin[0];oy=twin[1]-16;
                }
                const mirror=face===1?-1:1;
                result.push([index.get(fire.sprites[j].key),a*mirror,u,c*mirror,d,(x-ox)*mirror,y-oy,alpha,len,role]);
            }
            return result;
        });
        clips.push([100+n,frames]);
    }
    return clips;
}

module.exports = function encodePoses(index, north, lord, read) {
    const clips=poses(index, north, lord, read);
    const size=clips.reduce((n,[,frames])=>n+3+frames.reduce((n,rows)=>n+1+18*rows.length,0),1);
    const buffer=Buffer.alloc(size);
    let p=0;
    const u8=n=>p=buffer.writeUInt8(n,p);
    const u16=n=>p=buffer.writeUInt16LE(n,p);
    const i16=n=>p=buffer.writeInt16LE(Math.round(n),p);

    u8(clips.length);
    for(const [id,frames] of clips){
        u8(id);u16(frames.length);
        for(const rows of frames){
            u8(rows.length);
            for(const [sprite,a,b,c,d,x,y,alpha,len,role] of rows){
                if(sprite===undefined)throw Error('Missing sprite in '+id);
                u16(sprite);u8(role);u8(Math.round(alpha*255));
                for(const n of [a,b,c,d])i16(n*4096);
                i16(x*16);i16(y*16);u16(Math.round(len*16));
            }
        }
    }
    if(p!==size)throw Error('Pose block length mismatch');
    return buffer;
};
