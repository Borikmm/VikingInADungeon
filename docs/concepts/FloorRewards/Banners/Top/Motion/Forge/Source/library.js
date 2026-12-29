'use strict';
// Coordinates are in the same design units as Top/Layout.json. Preview ranges
// are scrub points in the reference movie, never timers for granting a reward.
const ForgeKit=(()=>{
 const groups=['Окно','Появление','Ожидание','Наведение','Выбор'];
 const clips=[];
 let group=0;
 function add(id,name,anchor,range,description,art,params={}){
  const [start,at,end]=range;
  clips.push({id,name,group:groups[group],anchor,preview:{start,at,end},description,
    textures:art?art.split(' '):[],...params});
 }
 const open=[0,.23,1.3],idle=[1.25,1.78,4.52],hit=[.43,.68,1.85],
       focus=[3.35,3.72,4.68],take=[4.75,4.99,6.45];
 const windowBack='window.back',header='heading',card='card.root',medal='card.medal',button='card.cta';
 const burst='spark ember star glow-heat';
 add('shade','Затемнение','window.shade',open,'Поле остаётся на месте, затемнение нарастает за 0,28 с.','',{time:.28,from:0,to:1,ease:'smoothstep'});
 add('heat','Тёплый свет',windowBack,idle,'Подсветка над заголовком и у нижних углов плавно меняет яркость.','glow-sky glow-hot',
  {centres:[[800,48,850,225],[0,865,335,480],[0,904,310,95]],mirrorX:1600,frequencyRad:2.3,fadeIn:.38});
 add('fire','Огонь в углах',windowBack,idle,'Огонь идёт вверх от краёв поля, за картами. Стороны горят в разном ритме.','glow-heat glow-hot star',
  {perSide:42,xReach:234,yReach:204,cyclesPerSecond:[.42,.92],rightPhase:.37});
 add('rays','Лучи у пола',windowBack,idle,'Два веера лучей медленно поворачиваются под нижними углами.','rays beam',
  {centres:[[0,920],[1600,920]],radius:450,angularSpeedRad:.11,alpha:.25});
 add('embers','Летящие угольки',windowBack,idle,'Угольки перемещаются независимо. Каждый гаснет у конца своей траектории.','ember glow-heat',
  {count:100,travelY:-970,swayX:40,cyclesPerSecond:[.07,.24]});
 add('header','Вход заголовка',header,open,'Полотно опускается на 148 единиц и слегка пружинит.','',
  {fromY:-148,duration:.45,alphaIn:.18,ease:'cubicOut',settleAt:.26,overshoot:12});
 add('actions','Боковые кнопки','window.actions',open,'«Осмотр» появляется справа, переброс слева. Кнопка лечения проявляется на месте.','',
  {duration:.45,alphaStart:.05,alphaTime:.32,fromX:{inspect:180,roll:-180,heal:0}});
 add('axes','Поворот секир','heading.axe',open,'Секиры разворачиваются зеркально и продолжают слегка покачиваться.','',
  {initialDeg:72,settleAt:.26,idleDeg:3,angularSpeedRad:2,mirrored:true});
 add('axe-light','Свет на лезвиях','heading.axe',idle,'За секирой загорается ореол, на кромке вспыхивает звезда.','glow-heat star',
  {glint:[31,-35],cyclesPerSecond:.56,rightPhase:.54});
 add('axe-hit','Искры у секир','heading.axe',[.26,.51,1.72],'На входе от каждой секиры отлетают 29 искр.',burst,
  {start:.33,burst:{count:29,scale:.83,vy:0,seeds:[0,37]}});
 add('headline','Блик на заголовке',header,idle,'Две светлые точки проходят по верхней кромке навстречу друг другу.','flash star',
  {period:2.95,y:25,travelX:610});
 group=1;
 add('arrival','Падение знамени',card,[0,.57,1.88],'Первая карта входит через 0,18 с. Следующие стартуют с шагом 0,145 с. После удара ткань распрямляется.','',
  {start:.18,stagger:.145,flight:.35,alphaIn:.19,fromY:-288,settleY:23,stretch:.066,compactTravel:.62});
 add('impact','Искры перекладины','card.pole',hit,'В момент приземления от двух креплений расходятся искры. Начало отсчитывается отдельно для каждой карты.',burst,
  {localTime:'land',offset:[15,20],compactOffset:[15,8],burst:{count:41,scale:1,vy:-88,seeds:[-97,97],perCardSeed:5}});
 add('ring-land','Кольцо удара',medal,hit,'Короткая вспышка раскрывается от значка и гаснет внутри области иллюстрации.','shock ring flash glow-heat',
  {localTime:'land',ring:{radius:80,duration:.65,strength:.85}});
 add('stars','Звёзды редкости','card.quality',hit,'Звёзды появляются по одной с интервалом 82 мс. Число берётся из редкости. У карт пути звёзд нет.','',
  {firstScaleAt:-.24,firstBounceAt:-.12,localTime:'land',stagger:.082,range:[0,5],glintScale:.12});
 add('pole','Свет по перекладине','card.pole',[.49,.77,1.67],'Узкая полоса проходит от края к краю при падении и наведении. Верхняя метка закрыта маской. У компактных карт перекладины нет.','sweep',
  {events:['land','hover'],duration:.65,alpha:[.85,.92],rect:[0,8,'width',25],compact:false});
 add('shine','Блик кнопки',button,[.64,1.05,1.78],'Один блик при посадке, наведении и подтверждении. Ограничен формой кнопки.','sweep',
  {events:['land','hover','confirm'],delay:[.17,0,0],duration:[.7,.64,.68],alpha:[.49,.57,.9]});
 group=2;
 add('crest','Движение медальона',medal,idle,'Движется вся группа значка с рамкой. Ленты с текстом остаются на месте.','',
  {amplitude:2.5,angularSpeedRad:3.2,phaseStep:1.83,focusY:-3,compactScale:.55});
 add('wings','Взмах крыльев','card.medal.wing',[1.58,2.4,3.4],'Золотая основа и цветная вставка каждого крыла вращаются вместе у внутреннего края.','',
  {pivotX:[.88,.12],mirrored:true,idleDeg:3.1,hoverDeg:-6,accentDeg:-9,landingDeg:-12});
 add('icon','Движение значка','card.art',[1.84,2.33,4.68],'Часы совершают полный оборот, «Раскол» делает двойной взмах. Щит и остальные значки качаются и возвращаются.','',
  {idleScale:.048,focusScale:.105,chosenScale:.085,speed:{from:.06,duration:.96,deg:360},Split:{duration:1,deg:21},other:{duration:1,deg:-19}});
 add('aura','Ореол медальона',medal,idle,'Два тёплых пятна за краями медальона поддерживают движение огненных дуг.','glow-hot glow-heat',
  {centres:[[76,0,72,76],[69,-11,29,39]],mirrored:true});
 add('arcs','Огненные дуги',medal,idle,'Три дуги движутся на разном расстоянии от центра. У каждой своя скорость и звезда на конце.','arc star',
  {radius:[73,80,87],angularSpeedRad:[1.5,1.85,2.2],phaseDeg:[0,120,240],samples:24});
 add('cinders','Искры у крыльев',medal,idle,'Мелкие горячие частицы поднимаются по обе стороны от значка.','ember glow-heat',
  {count:22,travelY:-148,cyclesPerSecond:[.45,.77]});
 add('glints','Звёздочки вокруг значка',medal,idle,'Каждая точка поднимается, вращается и гаснет. Их число растёт с редкостью.','star',
  {base:4,perTier:2,travelY:-153,cyclesPerSecond:[.35,.59]});
 add('rim','Огоньки по шву','card.edge',idle,'Два огонька с короткими хвостами обходят шов по длине контура.','trail star glow-heat',
  {cyclesPerSecond:.235,count:2,phaseStep:.27,tailFraction:.055,segments:11});
 group=3;
 add('lift','Подъём карточки',card,focus,'При наведении или фокусе карта поднимается и увеличивается. При уходе возвращается в исходную точку.','',
  {enter:.15,exit:.17,autoEnter:.19,autoExit:.18,dy:-8,scale:1.021,compactTravel:.62});
 add('backlight','Луч за картой','card.back',focus,'Веер лучей и мягкая засветка выделяют активную карту. После выбора лучи ярче.','glow-heat rays',
  {factor:1.5,angularSpeedRad:.24,alphaFocus:.33,alphaChosen:.68});
 add('outline','Золотая обводка','card.edge',focus,'По периметру появляется светлый кант с бликами на углах. Текст верхней метки остаётся чистым.','edge star glow-heat',
  {width:2.4,alpha:.92,lightRadius:41});
 add('ring-focus','Кольцо при наведении',medal,focus,'В момент входа фокуса вокруг значка один раз расходится тонкое кольцо.','shock ring flash glow-heat',
  {localTime:'hover',ring:{radius:67,duration:.5,strength:.54}});
 add('hover-sparks','Искры при наведении',medal,focus,'Две небольшие россыпи поднимаются от значка один раз при входе.',burst,
  {localTime:'hover',xFromCentre:70,burst:{count:21,scale:.72,vy:-45,seeds:[-4,4]}});
 add('cta','Отклик кнопки',button,focus,'Кнопка «Выбрать» становится крупнее. Галочка и текст подтверждения сохраняют собственную разметку.','',
  {scaleIncrement:{focus:.045,chosen:.028}});
 add('press','Нажатие',card,[4.49,4.82,5.08],'Удержание слегка сжимает активную карту. Уход с неё отменяет нажатие.','',
  {dy:4,scaleDelta:-.022,compactTravel:.62});
 group=4;
 add('confirm','Подтверждение',card,take,'На выбранной карте сразу видна галочка. Остальные приглушаются. Вся раздача защищена от второго выбора.','',
  {dy:-8,scale:1.022,hitY:-9,hitScale:.058,omega:24,attenuation:6,othersAlpha:.51,dimTime:.4,gameHandoff:.16});
 add('ring-take','Вспышка выбора',medal,take,'Самое яркое кольцо возникает в момент выбора. В кадре 0,16 с уже видна отдача.','shock ring flash glow-heat',
  {localTime:'confirm',ring:{radius:111,duration:.75,strength:1.48}});
 add('upper-burst','Верхние искры','card.pole',take,'Два верхних крепления одновременно выбрасывают искры.',burst,
  {localTime:'confirm',offset:[15,20],compactOffset:[15,8],burst:{count:42,scale:1,vy:-68,seeds:[34,36]}});
 add('lower-burst','Нижние искры','card.bottom',take,'Из двух нижних углов вылетают более длинные искры. У основания остаётся тёплое пятно.',burst+' glow-hot',
  {localTime:'confirm',inset:[15,71],compactInset:[15,12],burst:{count:62,scale:1.45,vy:-178,seeds:[46,48]}});
 add('trails','След к секирам','card.back',[4.8,5.15,5.97],'При выборе две звезды поднимаются от концов перекладины к секирам. Траектория проходит за заголовком.','trail glow-heat star',
  {localTime:'confirm',duration:.94,startInset:[17,18],offsetX:48,offsetY:-58,trailSegments:20});
 add('echo','Ответ секир','heading.axe',[5,5.32,6.51],'Через 0,24 с секиры отвечают искрами, если окно ещё на экране. В игре ради этого не задерживать переход.',burst,
  {localTime:'confirm',delay:.24,burst:{count:38,scale:1.22,vy:0,seeds:[0,37]}});
 return {groups,clips};
})();
