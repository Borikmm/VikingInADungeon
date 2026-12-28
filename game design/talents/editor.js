'use strict';

window.balance=(()=>{
  const save=$('#saveBook'), changes=$('#changes'), review=$('#review');
  const storage='viking-balance-draft-v1', offline=location.protocol==='file:';
  const ranges={arrows:true,magic:true,barrier:true};
  const keyOf=(id,index)=>draft?.book.ranks[id]?.[index]?.fields||[];
  const dirty=k=>!!draft.edits[k];
  const changed=()=>Object.keys(draft?.edits||{});
  const blocked=k=>draft.invalid(k)||draft.conflict(k);
  let draft, editing=false, loading=false, error='', saved=false;
  const previousLimit=new Map();

  function display(f,n){
    if(n==='')return '…';
    if(f.kind==='uses'&&n===0)return '∞';
    if(f.kind==='rarity')return classes[n-1]||n;
    if(ranges[f.kind])return n?'Да':'Нет';
    return n;
  }
  function field(key){
    const f=draft.book.fields[key], n=draft.current(key);
    const unlimited=f.kind==='uses'&&n===0;
    const min=f.kind==='uses'?1:f.min;
    const options=f.kind==='rarity'?classes:ranges[f.kind]?['Нет','Да']:null;
    const select=options?.map((name,i)=>{
      const v=i+f.min;
      return `<option value="${v}" ${v===n?'selected':''}>${name}</option>`;
    }).join('');
    const number=`<input type="number" step="1" min="${min}" max="${f.max}" value="${unlimited?'':n}"
      data-key="${key}" ${unlimited?'disabled placeholder="∞"':''} aria-label="${f.label}">`;
    const toggle=f.kind==='uses'?`<label class="unlimited"><input type="checkbox" data-always="${key}" ${unlimited?'checked':''}>Без ограничений</label>`:'';
    const optionsLabel=f.label;
    return `<div data-knob="${key}" title="${f.sheet} · ${f.cell}">
      <div class="setting-row"><span>${f.label}<small>${options?'':min+'–'+f.max}</small></span>
        ${options?`<select aria-label="${optionsLabel}" data-key="${key}">${select}</select>`:number}
        <button data-undo="${key}" title="Вернуть значение из Excel" aria-label="Вернуть значение из Excel">${icon('undo')}</button>
      </div>${toggle}<div class="problem" role="status"></div>
    </div>`;
  }
  function advice(id,i){
    if(['fury','guard','swing','riposte'].includes(id))return 'Оба ранга связаны. Бонус I равен указанному числу, II — вдвое больше.';
    if(id==='bastion')return 'Запас блоков общий для обоих рангов. Защита за блок меняется на II ранге.';
    if(id==='Push')return '−1 означает половину текущего здоровья с округлением вниз, минимум 1.';
    if(id==='Roll')return 'В бою нет расхода за этаж. 0 отключает перекат. Число врагов в тексте игры задано словами.';
    if(id==='Pin')return 'При силе 0–1 задерживается цель, от 2 — ещё один сосед. В тексте игры число целей задано словами.';
    if(id==='Chime'&&i<2)return 'Описание в книге не содержит подстановки бонуса. Число учтено в расчёте.';
    if(id==='agility'||id==='speed')return 'Интервал 1 даёт дополнительное действие каждый ход.';
    if(id==='Lure')return 'После каждого блока на поле остаётся отдельный щит.';
    if(growth[id])return 'Предел задаёт суммарную прибавку за вылазку.';
    return '';
  }
  function startHelp(){
    return 'Запустите <strong>start.cmd</strong> в папке карты и перейдите в <a href="http://127.0.0.1:8765/">редактор Excel</a>.';
  }
  function settings(t,i){
    const keys=keyOf(t.id,i);
    const hint=advice(t.id,i);
    let controls='';
    if(editing){
      if(keys.length){
        controls=`<fieldset ${loading?'disabled':''}>${keys.map(field).join('')}</fieldset>
          ${hint?`<small>${hint}</small>`:''}`;
      }else controls=`<small>${offline?startHelp():draft?'В книге нет листа «Новые таланты».':esc(error)||'Читаю книгу…'}</small>`;
    }
    return `<div class="settings">
      <button id="tune" aria-expanded="${editing}">${icon('tune')} Настройки <span>${editing?'Свернуть':'Ранг '+roman[i]}</span></button>
      ${controls}</div>`;
  }
  function mark(){
    const keys=changed(), invalid=keys.filter(blocked);
    save.disabled=!offline&&(!keys.length||!!invalid.length||loading);
    save.title=offline?'Как открыть редактор для записи в Excel':invalid.length?'Разберите отмеченные правки':keys.length?'Записать все изменения в Баланс.xlsx':'Нет изменений для записи';
    save.querySelector('b').hidden=!keys.length;
    save.querySelector('b').textContent=keys.length;
    changes.dataset.status=offline?'offline':error||invalid.length?'error':draft?.book.busy?'busy':draft?'ok':'';
    changes.title=offline?'Как подключить Excel':error||(!draft?'Читаю книгу…':draft.book.busy?'Книга открыта в Excel':'Баланс.xlsx · Все изменения');
    if(!review.hidden)summary();
    if(!draft)return;
    for(const n of world.querySelectorAll('.node')){
      const id=n.dataset.id;
      n.classList.toggle('edited',draft.book.ranks[id]?.some(row=>row.fields.some(dirty))||false);
    }
    for(const b of inside.querySelectorAll('[data-rank]')){
      b.classList.toggle('edited',keyOf(focus,b.dataset.rank-1).some(dirty));
    }
    for(const row of inside.querySelectorAll('[data-knob]')){
      const key=row.dataset.knob,f=draft.book.fields[key];
      const input=row.querySelector('[data-key]');
      input.setAttribute('aria-invalid',draft.invalid(key));
      row.classList.toggle('pending',dirty(key));
      const undo=row.querySelector('[data-undo]');
      undo.disabled=!dirty(key);
      undo.title='Вернуть из Excel · '+display(f,f.value);
      row.querySelector('.problem').textContent=draft.invalid(key)?`Целое от ${f.min} до ${f.max}`:
        draft.conflict(key)?'Это поле изменено и в Excel. Сверьте правки слева.':'';
    }
  }
  function summary(){
    const keys=changed();
    const status=offline?startHelp():loading?'Сверяю с Excel…':error?esc(error):
      draft?.book.busy?'Книга открыта в Excel. Закройте её перед записью.':
      saved?'Все правки записаны.':keys.length?'Сохранение запишет все правки сразу.':'Изменений нет.';
    const items=keys.map(k=>{
      const [{id,i},...linked]=draft.owners[k],f=draft.book.fields[k];
      const ranks=[i,...linked.map(o=>o.i)].map(x=>roman[x]).join(' и ');
      return `<div class="delta"><button data-location="${k}">
        <strong>${esc(title(id))} ${ranks}</strong>
        <span>${f.label} · ${display(f,f.value)} → ${display(f,draft.current(k))}</span>
        </button><button data-undo="${k}" title="Вернуть из Excel" aria-label="Вернуть из Excel">${icon('undo')}</button>
        ${draft.invalid(k)?'<div class="problem">Проверьте значение</div>':draft.conflict(k)?
          `<div class="resolve">В Excel другое число<button data-keep="${k}">Оставить моё</button><button data-undo="${k}">Взять из Excel</button></div>`:''}</div>`;
    }).join('');
    review.innerHTML=`<div class="review-head"><strong>Баланс.xlsx</strong><button data-hide aria-label="Закрыть список">${icon('close')}</button></div>
      <p role="status">${status}</p>
      <fieldset ${loading?'disabled':''}>${items}
      ${offline?'':`<button class="reload-book" data-reload>${icon('undo')}Обновить из Excel</button>`}
      </fieldset>`;
  }
  function show(visible){
    review.hidden=!visible;
    changes.setAttribute('aria-expanded',visible);
    if(visible)summary();
  }
  function persist(){
    try{
      if(changed().length)sessionStorage.setItem(storage,JSON.stringify(draft.edits));
      else sessionStorage.removeItem(storage);
    }catch{}
  }
  function update(partial=false){
    persist();
    Tuning.apply(draft.book,draft.changes());
    if(!partial){
      const scroll=panel.scrollTop;
      render(false);
      panel.scrollTop=scroll;
    }else{
      const t=byId[focus],r=t.ranks[preview-1];
      inside.querySelector('.description').innerHTML=description(t,r);
      if(growth[focus]){
        const g=growth[focus],i=preview-1;
        $('#kills').max=Math.max(60,samples[focus],g.step[i]*Math.ceil(g.cap[i]/g.power[i]));
        $('#result').innerHTML=growthLine(focus);
      }
      mark();
    }
    window.onBalanceChange();
  }
  async function sync(write=false){
    if(loading||offline||write&&save.disabled)return;
    loading=true;
    error='';
    saved=false;
    const fieldset=inside.querySelector('.settings fieldset');
    if(fieldset)fieldset.disabled=true;
    mark();
    try{
      const response=await fetch('/api/talents',write?{
        method:'POST',headers:{'Content-Type':'application/json','X-Editor-Token':draft.book.token},
        body:JSON.stringify({version:draft.book.version,changes:draft.changes()})
      }:{cache:'no-store'});
      const data=await response.json();
      if(!response.ok)throw Error(data.error||'Проверьте доступ к книге.');
      let edits=draft?.edits;
      if(!edits)try{edits=JSON.parse(sessionStorage.getItem(storage))||{}}catch{}
      draft=Tuning.draft(data,write?{}:edits);
      loading=false;
      saved=write;
      update();
      if(write){
        show(false);
        toast('Изменения записаны в Баланс.xlsx');
      }else if(changed().some(blocked))show(true);
      else if(changed().length)toast('Черновик сохранён. Проверьте правки перед записью.');
    }catch(e){
      error=e instanceof TypeError?'Нет связи с редактором. Запустите start.cmd и обновите данные.':e.message;
      show(true);
    }finally{
      loading=false;
      const inputs=inside.querySelector('.settings fieldset');
      if(inputs)inputs.disabled=false;
      mark();
    }
  }

  inside.addEventListener('input',e=>{
    const el=e.target,{key,always}=el.dataset;
    if(loading||!draft||!(key||always))return;
    saved=false;
    if(always){
      if(el.checked)previousLimit.set(always,draft.current(always));
      draft.set(always,el.checked?0:previousLimit.get(always)||draft.book.fields[always].value||1);
      update();
    }else{
      const n=el.value===''?'':Number(el.value);
      draft.set(key,n);
      update(el.tagName==='INPUT'&&!(draft.book.fields[key].kind==='uses'&&n===0));
    }
  });
  function act(e){
    const button=e.target.closest('button');
    if(!button)return;
    const {hide,reload,location,undo,keep}=button.dataset;
    if(hide!==undefined){show(false);return}
    if(button.id==='tune'){
      editing=!editing;
      if(!editing&&build.ranks.has(focus)&&build.blocker(byId[focus]))preview=build.ranks.get(focus);
      render();
      if(editing)$('#tune').scrollIntoView({block:'nearest'});
      return;
    }
    if(loading)return;
    if(reload!==undefined){sync();return}
    if(location){
      const {id,i}=draft.owners[location][0];
      editing=true;
      show(false);
      focus=id;
      showBuild=false;
      preview=i+1;
      render();
      panTo(id);
      inside.querySelector('[data-key="'+location+'"]')?.focus();
      return;
    }
    if(undo||keep){
      if(undo)delete draft.edits[undo];
      else draft.set(keep,draft.current(keep));
      saved=false;
      update();
    }
  }
  inside.addEventListener('click',act);
  review.addEventListener('click',act);
  changes.onclick=()=>show(review.hidden);
  save.onclick=()=>offline?show(true):sync(true);
  document.addEventListener('keydown',e=>{
    if(e.key==='Escape')show(false);
    if((e.ctrlKey||e.metaKey)&&e.key.toLowerCase()==='s'&&$('#lab').hidden&&!offline){
      e.preventDefault();
      sync(true);
    }
  });
  queueMicrotask(()=>{
    render(false);
    if(!offline)sync();
  });
  return {settings,mark,get editing(){return editing}};
})();
