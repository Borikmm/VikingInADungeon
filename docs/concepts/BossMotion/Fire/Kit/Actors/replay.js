'use strict';
// Accept preloaded PNGs keyed by the exact relative file in manifest.sprites.
// The input context already carries any desired camera and output scale.
window.FireActors={
 draw(ctx,manifest,images,frame,role){
  const filter=role==null?null:manifest.roles.indexOf(role);
  for(const [id,a,b,c,d,x,y,alpha,length,owner] of frame){
   if(alpha<=0||(filter!==null&&owner!==filter))continue;
   const sprite=manifest.sprites[id],image=images[sprite.file];
   const [px,py]=sprite.pivot,[w,h]=sprite.size;
   ctx.save();ctx.transform(a,b,c,d,x,y);ctx.globalAlpha*=alpha;
   ctx.globalCompositeOperation=sprite.blend||'source-over';
   if(sprite.span){
    // Stretch only the straight middle of a joint. Both end caps stay circular.
    const tip=px+sprite.span;
    ctx.drawImage(image,0,0,px+1,h,-px,-py,px+1,h);
    if(length>0)ctx.drawImage(image,px,0,sprite.span,h,0,-py,length,h);
    ctx.drawImage(image,tip-1,0,w-tip+1,h,length-1,-py,w-tip+1,h);
   }else ctx.drawImage(image,-px,-py);
   ctx.restore();
  }
 }
};