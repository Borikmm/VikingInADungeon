'use strict';
// Read-only examples. The catalogue itself is exported by the game.
const Game=(()=>{
  const {talents,paths}=window.TALENTS;
  const styles=[
    ['forge','Кузница','Крупные ячейки и переключение между путями'],
    ['ash','Иггдрасиль','Таланты на ветвях мирового древа'],
    ['book','Книга саг','Названия и ранги рядом с иконками'],
    ['stars','Полярная ночь','Путь в центре созвездия'],
    ['banners','Знамёна','Все пути героя на одном экране']
  ];
  const upgrades=[
    ['edge','Заточка','+1 к урону','Для топора.'],
    ['heart','Закалка','+1 сердце','Запас здоровья станет больше.'],
    ['armor','Доспех','+1 к броне','Синее сердце вернётся в начале каждого этажа.'],
    ['roger','Сила Роджера','Здоровье +1, урон +1','Призывай его на каждом этаже.']
  ].map(([id,name,effect,description])=>({id,name,path:'None',ranks:[{effect,description,duration:'До конца вылазки'}],upgrade:true}));
  const branch=Object.fromEntries(paths.map((p,i)=>[p.id,{...p,path:p.id,pic:i+1,branch:true}]));
  const heroes=['Викинг','Лучник'].map((name,i)=>({name,id:'root'+i,pic:i?4:0,root:true,effect:'Выбери путь перед 5-м этажом',description:'Бери таланты после боя. Их описания останутся здесь даже после поражения.'}));
  const byId=Object.fromEntries([...heroes,...Object.values(branch),...talents,...upgrades].map(t=>[t.id,t]));
  const skills=id=>talents.filter(t=>t.path===id&&t.id!=='speed');
  const shared=skills('None');
  const boosts=[...upgrades.slice(0,3),byId.speed,upgrades[3]];
  const pathsOf=i=>Object.values(branch).filter(p=>p.hero===heroes[i].name);
  const primary=i=>i?'Sniper':'Thrower';
  const baseRank=t=>t.icon>=30&&t.icon<=40;
  const learned={swing:2,agility:3,Pin:2,Bounce:1,Rest:1,Hook:1,
    ambush:2,quiver:1,Charge:1,Stock:2,Pierce:2,Push:1,edge:3,heart:2,armor:1,speed:1};
  const mysteries=new Set(['Chips','Press','Dent','Roll','Barrel','Finish','Retreat','Chase','Wall','roger','haste']);
  const remembered={fury:1,guard:2,riposte:2,bastion:1,agility:3,quiver:1,movingShot:1,speed:2};
  const state={style:0,hero:0,path:'Thrower',section:'paths',id:'Pin',profile:'run',rank:0};
  const available=()=>[...pathsOf(state.hero).flatMap(p=>[p,...skills(p.id)]),...shared,...boosts];
  function status(t){
    if(t.root)return {known:true,count:1,active:true,seen:1,total:1};
    const total=baseRank(t)?t.ranks.length:1;
    const count=state.profile==='new'?0:t.branch?+(t.id===primary(state.hero)):learned[t.id]||0;
    const seen=state.profile==='all'?total:state.profile==='new'?0:Math.max(Math.min(total,count),mysteries.has(t.id)?0:remembered[t.id]??total);
    return {known:seen>0,count,active:count>0,seen,total};
  }
  const stat=()=>available().map(status).reduce(([n,d],t)=>[n+t.seen,d+t.total],[0,0]);
  const active=()=>available().filter(t=>!t.branch&&status(t).active);
  const list=()=>state.section==='paths'?skills(state.path):state.section==='shared'?shared:state.section==='boosts'?boosts:active();
  const shownName=t=>status(t).known?t.name:'Ещё закрыто';
  const icon=(t,more='')=>{
    if(!status(t).known)return '<i class="unknown-mark">?</i>';
    const pic=(type,i,cols,rows,scale=1)=>`<canvas class="icon ${type} ${more}" data-art="${type} ${i} ${cols} ${rows}" width="176" height="176" style="--s:${scale}" aria-hidden="true"></canvas>`;
    if(t.branch||t.root)return pic('portrait',t.pic,3,2,1.08);
    if(t.id==='edge')return pic('symbols',state.hero?7:1,4,2,.83);
    if(t.id==='heart')return pic('objects',8,3,3,.87);
    if(t.id==='armor')return pic('symbols',5,4,2,.83);
    if(t.id==='roger')return pic('companions',2,2,2,.94);
    return pic('talent',t.icon,8,6,.87);
  };
  const pathKey=t=>['red','blue','green','indigo','pine'][t.pic-1];
  function reset(hero,profile){
    byId.edge.ranks[0].description=hero?'Для лука.':'Для топора.';
    Object.assign(state,{hero,profile,path:primary(hero),section:'paths',id:profile==='new'?'root'+hero:hero?'ambush':'Pin',rank:0});
  }
  return {styles,byId,branch,heroes,pathsOf,skills,primary,baseRank,state,available,status,stat,active,list,shownName,icon,pathKey,reset};
})();
