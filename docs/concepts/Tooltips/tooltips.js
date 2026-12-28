"use strict";
const Hints = (() => {
  const {at,path,line,circle,cut,box,tile,rhombus,rivet,star,icon,knot,divider,tab,defs,surface,sides,gold,edge,lit}=Ink;
  const styles=[
    {name:'Кузница',id:'forge',widths:[488,564],head:101,margin:34,fg:'#fff8e9',title:'#fffff0',accent:'#ffcf56',bonus:'#79f8cf',muted:'#eddcc9'},
    {name:'Знамёна',id:'banners',widths:[492,560],head:91,margin:37,fg:'#fff7dd',title:'#fff4cb',accent:'#ffdc6b',bonus:'#a4ffda',muted:'#ffeabb'},
    {name:'Свиток',id:'scroll',widths:[526,590],head:131,margin:47,fg:'#3e1a12',title:'#712014',accent:'#9e2716',bonus:'#006450',muted:'#67321b'},
    {name:'Северный лёд',id:'ice',widths:[614,580],head:118,margin:35,fg:'#f0f9ff',title:'#f9ffff',accent:'#9af6ff',bonus:'#9ffdff',muted:'#cceaff'},
    {name:'Таверна',id:'hall',widths:[502,580],head:108,margin:42,fg:'#fff0cd',title:'#fff1c0',accent:'#ffcc5d',bonus:'#b2f6a0',muted:'#f6dcb1'}
  ];
  // Order, anchor points and text from the same fifth-floor combat state.
  const entries=[
    {id:'damage',name:'Удар топором',art:'axe',x:274,y:282,rows:[
      ['Базовый урон',1,'axe'],['Заточка',8,'blade'],['Берсерк',1,'helm'],
      ['Ярость',2,'fury'],['Заряд',3,'Charge'],['Задор',2,'Grit']
    ],note:'До защиты врага и бонусов по цели'},
    {id:'fury',name:'Ярость II',art:'fury',text:'*+2 к урону.* Если ты потеряешь красное сердце, следующий удар или бросок топора станет сильнее.',status:'Усиление готово'},
    {id:'guard',name:'Стойкость II',art:'guard',text:'Первый удар слабее. На каждом этаже первый удар врага нанесёт тебе на *2 урона* меньше.',status:'Снова сработает на следующем этаже',spent:true},
    {id:'charge',name:'Заряд',art:'Charge',text:'Потеря синего сердца усилит твою следующую атаку оружием на *3 урона.*',status:'Усиление готово'},
    {id:'split',name:'Раскол',art:'Split',text:'Когда оружие убивает врага, лишний урон получает враг прямо за ним. Максимум — *2 урона.*',status:'Осталось применений на этаже — 1',limited:true},
    {id:'stock',name:'Запасливость',art:'Stock',text:'Разбив ящик, ты получишь *1 синее сердце.*',status:'Осталось применений на этаже — 1',limited:true},
    {id:'grit',name:'Задор',art:'Grit',text:'Потеря красного сердца усилит следующий взмах топора на *2 урона.*',status:'Усиление готово'},
    {id:'press',name:'Дожим',art:'Press',text:'Если взмах топора убьёт одного из двух врагов, второй получит ещё *1 урона.*',status:'Осталось применений на этаже — 2',limited:true},
    {id:'speed',name:'Двойной ход II',art:'speed',text:'Каждый *3-й ход.* Ты можешь действовать дважды подряд до хода врагов.',status:'На новом этаже счёт ходов начнётся заново',cycle:true}
  ];
  entries.slice(1).forEach((e,i)=>{e.x=85+i%3*86;e.y=439+Math.floor(i/3)*86});
  // A second frame from the same run shows the preview before the three bonuses.
  const opening=entries.map(e=>{
    if(e.rows)return {...e,rows:e.rows.slice(0,3)};
    if(e.id==='guard')return {...e,status:'Осталось применений на этаже — 1',limited:true,spent:false};
    if(['fury','charge','grit'].includes(e.id))return {...e,status:'Срабатывает каждый раз',cycle:true};
    return e;
  });
  const ctx=document.createElement('canvas').getContext('2d');
  function length(value,size,font='Nunito'){
    ctx.font=`${font==='Nunito'?900:400} ${size}px "${font}"`;
    return ctx.measureText(value.replaceAll('*','')).width;
  }
  function fit(txt,size,w,font){
    return Math.min(size,Math.floor(size*w/length(txt,size,font)));
  }
  const xml=s=>String(s).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;');
  function label(value,x,y,size,color,anchor='middle',font='Nunito',stroke='',sw=0){
    const attrs=stroke?` stroke="${stroke}" stroke-width="${sw}" paint-order="stroke"`:'';
    const baseline=Math.round(y+size*(font==='Ponomar' ? .33 : .35));
    return `<text x="${x}" y="${baseline}" font-size="${size}" font-family="${font}" font-weight="${font==='Ponomar'?400:900}" text-anchor="${anchor}" fill="${color}"${attrs}>${value}</text>`;
  }
  // Wrap at whole words. Keep marked phrases and short Russian prepositions together.
  function flow(value,limit,size){
    const tokens=value.match(/\*[^*]+\*|\S+/g)||[];
    const res=[];let row='';
    for(let i=0;i<tokens.length;i++){
      let atom=tokens[i];
      if(/^(?:и|в|до|к|на|по|с|от|или|—|за|из|не|ты|он|а)$/i.test(atom)&&i+1<tokens.length)atom+=' '+tokens[++i];
      const next=row?row+' '+atom:atom;
      if(row&&length(next,size)>limit){res.push(row);row=atom}
      else row=next;
    }
    if(row)res.push(row);
    // Balance a short last line instead of leaving a single word.
    if(res.length>1){
      let j=res.length-1,parts=res[j-1].split(' ');
      while(length(res[j],size)<.45*limit&&parts.length>2){
        let n=1;
        if(/^(?:и|в|до|к|на|по|с|от|или|—|за|из|не|ты|он|а)$/i.test(parts.at(-2)))n++;
        const tail=parts.slice(-n).join(' '),next=tail+' '+res[j];
        if(tail.includes('*')||length(next,size)>limit*.9)break;
        parts=parts.slice(0,-n);res[j-1]=parts.join(' ');res[j]=next;
      }
    }
    return res;
  }
  function lines(rows,x,y,size,step,color,accent,anchor='middle'){
    return rows.map((row,i)=>{
      let text=xml(row).replace(/\*([^*]*)\*/g,(_,s)=>`<tspan fill="${accent}">${s}</tspan>`);
      return label(text,x,y+i*step,size,color,anchor);
    }).join('');
  }
  function heading(i,t,w,e){
    const s=xml(e.name);
    switch(i){
      case 0:
        return label(s,110,52,fit(s,37,w-197),t.title,'start','Nunito','#111522',3);
      case 1:{
        const n=fit(s,36,w-178),x=Math.round((w-length(s,n)-64)/2);
        return tab(x+23,37,54,e.art,1)+label(s,x+62,37,n,t.title,'start','Nunito','#681418',3.3);
      }
      case 2:
        return label(s,122,84,fit(s,45,w-221,'Ponomar'),t.title,'start','Ponomar',t.title,1.3)+divider(w,123,'#a45225',42);
      case 3:
        return label(s,w/2,80,fit(s,37,w-109),t.title,'middle','Nunito','#062249',3.5)+divider(w,110,'#72dafa',36);
      case 4:
        return label(s,133,49,fit(s,37,w-205),t.title,'start','Nunito','#43170e',4);
    }
  }
  function check(x,y,mark,color,fill){
    const sign=mark==='ready'?line('M-7 0L-2 5L8 -6',color,4):
      mark==='cycle'?line('M-7 -7H7L-6 7H6L-7 -7',color,2.4):
      mark==='spent'?line('M-6 0H6',color,3.8):rhombus(0,0,6,color);
    return at(x,y,circle(0,0,13,fill)+sign);
  }
  function status(i,t,w,y,e){
    const m=i===2?39:28;
    const size=i===2?24:25;
    const parts=flow(e.status,w-2*m-78,size);
    const step=30,h=parts.length*step+24,cy=y+h/2;
    const max=Math.max(...parts.map(s=>length(s,size)));
    const mark=e.cycle?'cycle':e.spent?'spent':e.limited?'count':'ready';
    const color=e.spent?t.muted:t.bonus;
    let band='';
    switch(i){
      case 0:band=path(cut(m,y,w-2*m,h,12),e.spent?'#323344':'#10383a','#36595c',2);break;
      case 1:band=tile(m,y,w-2*m,h,15,e.spent?'#232d3d':'url(#mint)','#061b24',3)+
        tile(m+3,y+3,w-2*m-6,h-6,13,'none',e.spent?'#847a5e':'#64bfa1',1.8);break;
      case 2:band=divider(w,y+1,'#ae6530',47);break;
      case 3:band=path(cut(m,y,w-2*m,h,17),'#123966','#679ad2',2)+
        sides(w,rhombus(m+5,cy,6,'url(#silver)','#071f3c',1.5));break;
      case 4:band=path(cut(m,y,w-2*m,h,12),'#29130c','#93512b',2)+
        sides(w,rivet(m+10,cy,3.5));break;
    }
    const ink=i===1&&!e.spent?'#fffbd9':color;
    band+=check((w-max)/2-18,cy+(i===2?4:0),mark,i===2?'#fff2bb':'#0a262a',ink);
    return {svg:band+lines(parts,w/2+19,y+26+(i===2?4:0),size,step,ink,ink),end:y+h+[26,34,46,27,32][i]};
  }
  function talent(i,t,w,e){
    const left=i===0||i===2||i===4;
    const pad=t.margin+5, bodySize=i===2?28:29;
    const leading=bodySize+8;
    const feature=left && e.text.match(/^\*([^*]+)\.\* (.+)$/);
    const content=feature?feature[2]:e.text;
    const rows=flow(content,w-pad*2,bodySize);
    let y=t.head+14,svg='';
    if(feature){
      const effect=xml(feature[1]);
      svg+=label(effect,pad,y+15,fit(effect,32,w-pad*2),t.accent,'start');
      y+=45;
    }
    svg+=lines(rows,left?pad:w/2,y+leading/2-2,bodySize,leading,t.fg,t.accent,left?'start':'middle');
    const bar=status(i,t,w,y+rows.length*leading+16,e);
    return {svg:svg+bar.svg,h:bar.end};
  }
  function damage(i,t,w,e){
    const sum=e.rows.reduce((s,row)=>s+row[1],0),m=t.margin;
    let a='',y=t.head+5;
    const two=i===3&&w>=580;
    const step=[43,43,41,two?53:43,43][i];
    for(let r=0;r<e.rows.length;r++){
      const [name,n,picture]=e.rows[r],v=(r&&n>0?'+':'')+n;
      const cy=y+Math.floor(r/(two?2:1))*step+Math.floor(step/2);
      const c=r?t.bonus:t.fg;
      if(i===3){
        const cw=two?Math.floor((w-2*m-12)/2):w-2*m;
        const x=m+(two?r%2:0)*(cw+12);
        const dy=two?22:19;
        a+=path(cut(x,cy-dy,cw,dy*2,9),'#091c39','#315582',2)+
          path(cut(x+2,cy-dy+2,59,dy*2-4,8),'#134574')+
          label(v,x+31,cy,26,c)+label(name,x+74,cy,fit(name,26,cw-83),t.fg,'start');
      }else{
        const s=i===2?27:28;
        const showIcon=i===0||i===4;
        const x=m+(showIcon?46:6);
        if(i===1){
          a+=tile(w-m-61,cy-18,63,36,13,r?'#052e31':'#082435','#20716a',1.6);
          if(r!==0)a+=line(`M${m} ${cy-22}H${w-m-72}`,'#64b1b2',1.3,.3);
        }else if(i===4){
          if(r%2===0)a+=tile(m-9,cy-20,w-2*m+18,40,7,'#56271c');
        }else{
          const x1=Math.ceil(x+length(name,s)+14),x2=w-m-64;
          if(x2>x1)a+=line(`M${x1} ${cy+5}H${x2}`,i===2?'#995828':'#8297b2',2,.52,'stroke-dasharray="1 9"');
        }
        if(showIcon)a+=icon(picture,m+17,cy,36);
        a+=label(name,x,cy,s,t.fg,'start');
        a+=label(v,w-m-(i===1?29:4),cy,30,c,i===1?'middle':'end');
      }
    }
    y+=Math.ceil(e.rows.length/(two?2:1))*step+9;
    const mid=y+31;
    if(i===0){
      a+=path(cut(26,y,w-52,61,13),'#080e19','#b78336',2.4)+
        path(`M${w-131} ${y}H${w-39}l13 13v35l-13 13h-115Z`,'url(#yellow)','#eab850',1.4)+
        label('Итого',48,mid,32,t.accent,'start')+label(sum,w-86,mid,44,'#170e0a');
    }
    if(i===1){
      a+=tile(27,y,w-54,61,15,'url(#yellow)',edge,3)+tile(31,y+4,w-62,53,12,'none','#fff7a4',1.8)+
        label('Итого',m+14,mid,32,'#4e1b06','start')+label(sum,w-m-12,mid,43,'#471605','end');
    }
    if(i===2){
      a+=divider(w,y,'#883510',m-4)+label('Итого',m+5,mid+4,32,t.title,'start')+
        label(sum,w-m-3,mid+3,44,t.title,'end')+line(`M${m} ${y+63}H${w-m}`,'#bd783f',1.5);
    }
    if(i===3){
      a+=path(cut(m,y,w-m*2,60,21),'url(#cyan)','#052348',3)+
        sides(w,rhombus(m+26,mid,7,'#15588b')+rhombus(m+26,mid,3,'#ecffff'))+
        label('Итого',w/2-16,mid,31,'#07335b','end')+label(sum,w/2+10,mid,43,'#051c3d','start');
    }
    if(i===4){
      a+=path(cut(27,y,w-54,61,10),'url(#garnet)',edge,4)+
        path(cut(31,y+4,w-62,53,9),'none','#ffb962',2)+
        sides(w,rivet(44,mid,4))+
        label('Итого',66,mid,32,'#fff6d8','start')+label(sum,w-63,mid,45,'#ffe87e','end','Nunito','#4b160b',3);
    }
    const foot=flow(e.note,w-2*m+3,22);
    y+=77;
    a+=lines(foot,w/2,y+10,22,26,t.muted,t.muted);
    y+=foot.length*26+[22,27,50,24,30][i];
    return {svg:a,h:y};
  }
  function build(style,entry,width){
    const e=typeof entry==='number'?entries[entry]:entry,t=styles[style];
    const w=width||t.widths[e.rows?0:1];
    const inner=e.rows?damage(style,t,w,e):talent(style,t,w,e);
    const h=Math.ceil(inner.h),x=352;
    const anchor=e.rows?112:Math.round(h/2);
    // Leave the hero and the lower action bar visible even on the last row of badges.
    const y=Math.max(style===3?158:124,Math.min(688-h,e.y-anchor));
    const g=surface(style,w,h,e.art,e.y-y)+heading(style,t,w,e)+`<g id="details">${inner.svg}</g>`;
    return {x,y,w,h,top:style===3?41:11,art:g};
  }
  function svg(piece,x,y,w,h){
    return `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="${x} ${y} ${w} ${h}" stroke-linecap="round" stroke-linejoin="round" text-rendering="geometricPrecision">${defs()}${piece}</svg>`;
  }
  const card=data=>svg(data.art,-28,-data.top,data.w+50,data.h+data.top+17);
  return {styles,entries,opening,build,svg,card,flow};
})();
