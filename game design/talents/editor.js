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
  function textField(key,id,i){
    const f=draft.book.fields[key],owners=draft.owners[key];
    const shared=owners.some(o=>o.id!==id);
    const scope=shared?'Ловкость и Двойной ход':owners.length>1?'Все ранги':'Ранг '+roman[i];
    const attr=`id="text-${key}" aria-label="${f.label}" data-key="${key}" spellcheck="true" lang="ru"`;
    const content=esc(draft.view(id,i,key).text);
    const control=f.kind==='template'?`<textarea ${attr} rows="3">${content}</textarea>`:
      `<input ${attr} type="text" value="${content}">`;
    return `<div class="wording" data-knob="${key}" title="${f.file} · ${f.sheet} · ${f.cell}">
      <div class="setting-row"><label for="text-${key}">${f.label}</label><small>${scope}</small>
        <button data-undo="${key}" aria-label="Вернуть текст из Excel">${icon('undo')}</button>
      </div>${control}<div class="problem" role="status"></div><div class="bindings"></div>
    </div>`;
  }
  function fitText(input){
    if(input.tagName!=='TEXTAREA')return;
    input.style.height='auto';
    input.style.height=(input.scrollHeight+3)+'px';
  }
  function connections(row,view){
    const links=view.parts.filter(p=>p.key);
    const details=links.map(part=>{
      const label=draft.book.fields[part.key].label;
      const number=part.text.match(/^\d+/)[0];
      return `<button type="button" data-start="${part.start}" data-length="${number.length}"
        title="Выделить число в тексте"><b>${number}</b>${esc(label)}</button>`;
    }).join('');
    const fixed=view.parts.filter(p=>!p.key).map(p=>p.text);
    const note=fixed.length?`<span>По правилам игры · ${esc(fixed.join(', '))}</span>`:
      !links.length&&/\d/.test(view.text)?'<span>В этой строке числа не связаны с настройками.</span>':'';
    const target=row.querySelector('.bindings');
    target.innerHTML=details+note;
    target.hidden=!details&&!note;
  }
  function refreshFields(source){
    for(const input of inside.querySelectorAll('[data-key]')){
      const k=input.dataset.key,f=draft.book.fields[k],value=draft.current(k);
      if(input===source)continue;
      if(Tuning.isText(f)){
        const text=draft.view(focus,preview-1,k).text;
        if(input.value!==text)input.value=text;
        fitText(input);
      }else if(f.kind==='uses'){
        const unlimited=value===0;
        input.value=unlimited?'':value;
        input.disabled=unlimited;
        input.placeholder=unlimited?'∞':'';
        input.closest('[data-knob]').querySelector('[data-always]').checked=unlimited;
      }else if(input.value!==String(value))input.value=value;
    }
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
    return `<div data-knob="${key}" title="${f.file} · ${f.sheet} · ${f.cell}">
      <div class="setting-row"><span>${f.label}<small>${options?'':min+'–'+f.max}</small></span>
        ${options?`<select aria-label="${optionsLabel}" data-key="${key}">${select}</select>`:number}
        <button data-undo="${key}" title="Вернуть значение из Excel" aria-label="Вернуть значение из Excel">${icon('undo')}</button>
      </div>${toggle}<div class="problem" role="status"></div>
    </div>`;
  }
  function advice(id,i){
    if(id==='fury')return 'Клич притягивает ближайших обычных врагов. На IV ранге оглушает перемещённых.';
    if(id==='guard')return 'Снижение действует на каждый из первых ударов после удвоения урона.';
    if(id==='Grit')return 'Бонус за потерянные красные сердца складывается до следующего взмаха.';
    if(id==='Press'&&i===3)return 'Урон равен фактическому урону взмаха по выжившей цели.';
    if(['swing','riposte'].includes(id))return 'Бонус II вдвое больше I. Итоговый урон учитывает бонус ранга.';
    if(id==='bastion')return 'Запас блоков общий для трёх рангов. На II ранге меняется сила блока, на III щит поглощает весь удар.';
    if(id==='Push')return '−1 означает половину текущего здоровья с округлением вниз, минимум 1.';
    if(id==='Roll')return 'Сила задаёт число врагов в ряд. Начиная со II ранга соседние лучники и маги пропускают ход после приземления.';
    if(id==='Pin')return 'При силе 0–1 задерживается цель, от 2 — ещё один сосед. В тексте игры число целей задано словами.';
    if(id==='Chime'&&i===0)return 'Описание в книге не содержит подстановки бонуса. Число учтено в расчёте.';
    if(id==='agility'||id==='speed')return 'Короткий эффект общий у «Ловкости» и «Двойного хода». Интервал меняется отдельно для каждого ранга.';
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
        const textKeys=['name','effect','template'].map(kind=>keys.find(k=>draft.book.fields[k].kind===kind)).filter(Boolean);
        const numbers=keys.filter(k=>!Tuning.isText(draft.book.fields[k]));
        const linked=textKeys.some(k=>draft.view(t.id,i,k).parts.some(p=>p.key));
        controls=`<fieldset ${loading?'disabled':''}>
          ${textKeys.map(k=>textField(k,t.id,i)).join('')}
          ${linked?'<small class="sync-note">Числа в тексте и настройках меняются вместе.</small>':''}
          ${numbers.map(field).join('')}</fieldset>
          ${hint?`<small>${hint}</small>`:''}`;
      }else controls=`<small>${offline?startHelp():draft?'Для этого ранга не найдены числовые параметры.':esc(error)||'Читаю книгу…'}</small>`;
    }
    return `<div class="settings">
      <button id="tune" aria-expanded="${editing}">${icon('tune')} Настройки <span>${editing?'Свернуть':'Ранг '+roman[i]}</span></button>
      ${controls}</div>`;
  }
  function mark(){
    const keys=changed(), invalid=keys.filter(blocked);
    save.disabled=!offline&&(!keys.length||!!invalid.length||loading);
    save.title=offline?'Как открыть редактор для записи в Excel':invalid.length?'Разберите отмеченные правки':keys.length?'Записать все изменения в Excel':'Нет изменений для записи';
    save.querySelector('b').hidden=!keys.length;
    save.querySelector('b').textContent=keys.length;
    changes.dataset.status=offline?'offline':error||invalid.length?'error':draft?.book.busy?'busy':draft?'ok':'';
    changes.title=offline?'Как подключить Excel':error||(!draft?'Читаю книгу…':draft.book.busy?'Книга открыта в Excel':'Excel · Все изменения');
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
      input.setAttribute('aria-invalid',blocked(key));
      row.classList.toggle('pending',dirty(key));
      const undo=row.querySelector('[data-undo]');
      undo.disabled=!dirty(key);
      if(Tuning.isText(f)){
        const view=draft.view(focus,preview-1,key);
        undo.title='Вернуть текст из Excel · '+draft.view(focus,preview-1,key,true).text;
        const showLinks=!draft.invalid(key)&&f.kind!=='name';
        connections(row,showLinks?view:{parts:[]});
        fitText(input);
      }else undo.title='Вернуть из Excel · '+display(f,f.value);
      row.querySelector('.problem').textContent=draft.problem(key)||
        (draft.conflict(key)?'Это поле изменено и в Excel. Сверьте правки слева.':'');
    }
  }
  function changeLabel(owners){
    const groups=new Map();
    for(const {id,i} of owners){
      if(!groups.has(id))groups.set(id,[]);
      groups.get(id).push(roman[i]);
    }
    return [...groups].map(([id,ranks])=>esc(title(id))+' '+ranks.join(', ')).join(' · ');
  }
  function summary(){
    const keys=changed();
    const status=offline?startHelp():loading?'Сверяю с Excel…':error?esc(error):
      draft?.book.busy?'Перед записью закройте «Баланс.xlsx» и «Тексты.xlsx» в Excel.':
      saved?'Все правки записаны.':keys.length?'Сохранение запишет все правки сразу.':'Изменений нет.';
    const items=keys.map(k=>{
      const owners=draft.owners[k],{id,i}=owners[0],f=draft.book.fields[k];
      const before=Tuning.isText(f)?draft.view(id,i,k,true).text:display(f,f.value);
      const after=Tuning.isText(f)?draft.view(id,i,k).text:display(f,draft.current(k));
      return `<div class="delta"><button data-location="${k}">
        <strong>${changeLabel(owners)}</strong>
        <span>${f.label} · ${esc(f.file)}<br>${esc(before)} → ${esc(after)}</span>
        </button><button data-undo="${k}" title="Вернуть из Excel" aria-label="Вернуть из Excel">${icon('undo')}</button>
        ${draft.invalid(k)?'<div class="problem">'+esc(draft.problem(k))+'</div>':draft.conflict(k)?
          `<div class="resolve">В Excel другое значение<button data-keep="${k}">Оставить моё</button><button data-undo="${k}">Взять из Excel</button></div>`:''}</div>`;
    }).join('');
    review.innerHTML=`<div class="review-head"><strong>Изменения в Excel</strong><button data-hide aria-label="Закрыть список">${icon('close')}</button></div>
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
  function update(source=null){
    persist();
    Tuning.apply(draft.book,draft.changes());
    if(!source){
      const scroll=panel.scrollTop;
      render(false);
      panel.scrollTop=scroll;
    }else{
      const t=byId[focus],r=t.ranks[preview-1];
      inside.querySelector('h2').textContent=t.name;
      inside.querySelector('.description').innerHTML=description(t,r);
      refreshFields(source);
      if(draft.book.fields[source.dataset.key].kind==='name')drawMap();
      if(growth[focus]){
        $('#kills').max=growthLimit(focus,preview-1,samples[focus]);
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
        toast('Изменения записаны в Excel');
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
    }else if(Tuning.isText(draft.book.fields[key])){
      draft.editText(focus,preview-1,key,el.value);
      if(!draft.invalid(key)){
        const text=draft.view(focus,preview-1,key).text;
        if(text!==el.value){
          const caret=el.selectionStart;
          el.value=text;
          el.setSelectionRange(caret,caret);
        }
      }
      update(el);
    }else{
      const n=el.value===''?'':Number(el.value);
      draft.set(key,n);
      update(el.tagName==='INPUT'&&!(draft.book.fields[key].kind==='uses'&&n===0)?el:null);
    }
  });
  inside.addEventListener('focusout',e=>{
    const key=e.target.dataset.key;
    if(!key||!draft||!Tuning.isText(draft.book.fields[key])||draft.invalid(key))return;
    e.target.value=draft.view(focus,preview-1,key).text;
    fitText(e.target);
  });
  function act(e){
    const button=e.target.closest('button');
    if(!button)return;
    if(button.hasAttribute('data-start')){
      const control=button.closest('.wording').querySelector('[data-key]');
      const start=Number(button.dataset.start);
      control.focus();
      control.setSelectionRange(start,start+Number(button.dataset.length));
      return;
    }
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
