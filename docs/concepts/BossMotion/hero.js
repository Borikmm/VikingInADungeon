// The guardian in Paths.png and the axe in Objects.png use separate pivots.
// All pivots below are in the guardian crop (483 × 489), before camera scaling.
(() => {
  'use strict';
  const ink = '#060b10';
  const shape = d => new Path2D(d);
  const helmet = shape('M157 133 L148 0 H401 V204 L392 244 L367 231 L358 258 L345 254 L318 285 L308 269 L300 272 L267 242 L231 211 L211 201 L195 171 Z');
  const coat = shape('M143 178 L146 125 L151 129 L169 139 L198 159 L210 198 L242 200 L290 219 L353 231 L376 249 L358 292 L354 322 L416 375 V405 L365 414 L331 424 L292 451 L269 430 L246 441 L208 421 L195 414 Q299 295 182 211 L151 184 Z');
  const boot = shape('M309 442 L333 422 L384 410 L395 434 L442 456 L442 489 L303 489 Z');
  const forearm = shape('M380 253 L398 248 L403 212 L480 206 V341 L373 336 L360 322 L355 293 Z');
  const knuckles = shape('M419 216 L481 212 V299 L434 305 L429 278 L416 264 L419 253 L405 241 L410 228 Z');
  const shield = new Path2D();
  shield.ellipse(125,312,117.7,126.6,0,0,Math.PI*2);
  const shoulder = shape('M66 206 L82 132 L154 127 L195 151 L216 200 L205 207 Q132 179 66 206 Z');
  const brow = shape('M260 110 Q272 103 305 124 L310 141 L280 134 L264 132 Z');
  const jaw = shape('M275 163 Q303 178 338 169 Q334 187 329 184 Q297 183 275 163 Z');
  const cloak = shape('M115 168 Q148 126 197 190 L234 278 L208 408 Q174 402 143 414 L147 374 L125 327 L105 231 Z');
  const lamellae = shape('M320 314 L346 306 L357 324 L414 374 L419 405 L344 420 L328 413 L323 399 Z');
  const edge = shape('M139 211 Q168 199 206 205 L223 238 L226 350 L272 351 L251 420 L172 420 L127 381 Z');

  window.drawHero = function drawHero(ctx, images, state) {
    const {t=0,run=0,stride=0,hit=0,block=0,ready=0,chop=0} = state;
    const phase=stride*Math.PI*2;
    const swing=Math.sin(phase)*run, bounce=(1-Math.cos(phase*2))*run;
    const breath=Math.sin(t*3.1)*(1-run)*(1-hit);
    const brace=ready*(1-hit);
    const recoil=hit*(1-.65*block);
    const lean=-.31*recoil+.085*brace+.145*run+.055*block+.125*chop;
    const crouch=13*brace+18*block+15*recoil-6*bounce+4*breath;
    const dx=-18*recoil+6*run+4*brace;
    const pose=(x,y,r,sx,sy,draw)=>{
      ctx.save();
      ctx.translate(x,y);
      ctx.rotate(r);
      ctx.scale(sx,sy);
      draw();
      ctx.restore();
    };
    const segment=(mask)=>{
      ctx.save();
      ctx.clip(mask);
      ctx.drawImage(images.hero,0,0);
      ctx.restore();
    };
    const fill=(mask,c)=>{ctx.fillStyle=c;ctx.fill(mask)};
    function stroke(x,y,x2,y2,w,c) {
      ctx.strokeStyle=c;ctx.lineWidth=w;ctx.lineCap='round';
      ctx.beginPath();ctx.moveTo(x,y);ctx.lineTo(x2,y2);ctx.stroke();
    }
    function leg(sign) {
      const kneeX=253+sign*(61*(1-run)+67*swing)+dx, kneeY=390+crouch;
      const lift=Math.max(0,sign*Math.cos(phase))*run;
      const footX=255+sign*(108*(1-run)+93*swing+10*block)+27*lift;
      const footY=482-43*lift;
      const face=sign>0||run>.42?1:-1;
      const ankleX=footX-face*14;
      stroke(kneeX,kneeY,ankleX,footY-41,64,ink);
      stroke(kneeX,kneeY,ankleX,footY-41,44,'#163177');
      pose(footX,footY,-.25*lift,face,1,()=>{
        ctx.translate(-367,-482);
        segment(boot);
      });
    }
    ctx.save();
    ctx.scale(115/475,115/475);
    ctx.translate(-255,-482);
    leg(1);leg(-1);
    pose(265+dx,332+crouch,lean,1,1,()=>{
      ctx.translate(-265,-332);
      // The weapon follows the wrist. The fingers close around the haft.
      pose(357,286,.16*swing+.14*block-.13*brace+.15*recoil+.44*chop,1,1,()=>{
        ctx.translate(-357,-286);
        stroke(331,269,382,296,72,ink);
        stroke(331,269,382,296,50,'#19387b');
        segment(forearm);
        pose(436,265,.11+.14*swing-.08*brace+.23*recoil-.18*block+.86*chop,.75,.75,()=>{
          ctx.drawImage(images.heroAxe,-63,-252);
        });
        segment(knuckles);
      });
      // Painted backing fills the space revealed by the leading shield arm.
      fill(cloak,ink);
      fill(edge,ink);
      stroke(182,238,202,372,89,ink);
      stroke(182,238,202,372,66,'#112369');
      pose(542,0,0,-1,1,()=>segment(lamellae));
      stroke(140,310,248,316,38,ink);
      stroke(140,310,248,316,21,'#c87c1c');
      stroke(144,305,245,310,6,'#ffd965');
      segment(coat);
      pose(263,208,.035*breath-.17*recoil-.04*brace-.05*run,1,1,()=>{
        ctx.translate(-263,-208);
        segment(helmet);
        if (recoil>.35 || Math.sin(t*2.52)>.994) {
          fill(brow,'#ffb878');
          stroke(271,120,294,126,8,ink);
        }
        if(recoil>.35)fill(jaw,ink);
      });

      const sx=126+249*block+36*brace*(1-block)+18*swing-18*hit;
      const sy=311-48*block-23*brace*(1-block)-9*bounce-14*recoil;
      const elbowX=136+54*block, elbowY=274+21*brace*(1-block);
      stroke(151,194,elbowX,elbowY,102,ink);
      stroke(151,194,elbowX,elbowY,81,'#142d74');
      stroke(140,197,elbowX-9,elbowY,15,'#345cb0');
      stroke(elbowX,elbowY,sx,sy,84,ink);
      stroke(elbowX,elbowY,sx,sy,62,'#223b73');
      stroke(elbowX,elbowY-13,sx,sy-13,12,'#5173b6');
      if(block>.05){
        const angle=Math.atan2(sy-elbowY,sx-elbowX);
        pose(elbowX,elbowY,angle,1,1,()=>{
          for (const x of [3,42]){
            stroke(x,-39,x,38,26,ink);
            stroke(x,-34,x,34,17,'#f19818');
            stroke(x,-34,x,6,9,'#ffe06b');
          }
        });
      }
      pose(160,194,-.08*swing-.13*block,.99,1,()=>{
        ctx.translate(-160,-194);
        stroke(109,191,185,196,26,ink);
        segment(shoulder);
      });
      pose(sx,sy,-.055*breath+.19*swing+.37*block-.25*recoil,1-.23*block,1,()=>{
        ctx.translate(-125,-312);segment(shield);
      });
    });
    ctx.restore();
  };
})();
