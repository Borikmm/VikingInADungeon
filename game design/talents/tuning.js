'use strict';

const Tuning=(()=>{
  const weights=['common','unusual','rare','epic','legendary'];
  const isText=f=>['name','effect','template'].includes(f.kind);

  function apply(book,changes){
    const values=ExpeditionData.values;
    Object.assign(values,book.values);
    for(const [key,n] of Object.entries(changes))if(book.fields[key].kind==='value')values[key]=n;
    for(const [id,rows] of Object.entries(book.ranks)){
      const talent=byId[id];
      rows.forEach((base,i)=>{
        const row={...base,texts:book.texts};
        for(const key of base.fields){
          if(Object.hasOwn(changes,key))row[book.fields[key].kind]=changes[key];
        }
        if(row.name)talent.name=row.name;
        const parameters=ExpeditionData.feats[id]?.[i];
        if(parameters){
          for(const key of Object.keys(parameters))parameters[key]=row[key];
        }
        const text=RankText.format(talent,i,row,values);
        const weight=id==='Thor' ? 0 : values['draw.'+weights[row.rarity-1]];
        Object.assign(talent.ranks[i],text,{rarity:classes[row.rarity-1],weight});
      });
    }
  }

  function validate(f,value){
    if(!isText(f))return Number.isInteger(value)&&value>=f.min&&value<=f.max?'':('Целое от '+f.min+' до '+f.max);
    if(typeof value!=='string'||!value.trim())return 'Заполните поле.';
    if(value.length>f.max)return 'Максимум '+f.max+' символов.';
    if(/[<>\x00-\x09\x0b-\x1f\x7f-\x9f\ud800-\udfff\ufffe\uffff]/u.test(value))return 'Уберите разметку и служебные символы.';
    if(f.kind!=='template'&&value.includes('\n'))return 'Здесь нужна одна строка.';
    const markers=s=>(s.match(/\{[0-3]\}/g)||[]).sort().join('');
    if(/[{}]/.test(value.replace(/\{[0-3]\}/g,''))||markers(value)!==markers(f.value))
      return 'Сохраните все связанные значения.';
    return '';
  }

  // Дословные числа, дальность и формулировка про половину здоровья не
  // имеют своего поля. Не связываем их с совпавшим по величине уроном.
  function layout(book,id,i,key,get){
    const f=book.fields[key], row={...book.ranks[id][i],texts:book.texts}, values={...book.values};
    for(const k of row.fields){
      const field=book.fields[k],value=get(k);
      if(field.kind==='value')values[k]=value;
      else row[field.kind]=value;
    }
    const parts=[];
    const template=get(key);
    // Названия и свободные подписи могут содержать авторские числа. После
    // ввода первой цифры они не должны превращаться в параметры механики.
    const fixedRule=f.kind==='template'&&['Roll','Pin','bastion'].includes(id);
    if(!fixedRule&&!template.includes('{'))return {text:template,parts};
    let text='',pos=0;
    for(const match of template.matchAll(/\{[0-3]\}|\d+/g)){
      const token=match[0],slot=token.startsWith('{')&&RankText.binding(id,i+1,f.kind,token,row,values);
      const target=slot && (slot.key || (slot.kind&&row.fields.find(k=>book.fields[k].kind===slot.kind)));
      text+=template.slice(pos,match.index);
      const label=slot?slot.text:token;
      parts.push({token,text:label,start:text.length,key:row.fields.includes(target)?target:null,
        factor:slot?.factor??1,offset:slot?.offset??0});
      text+=label;
      pos=match.index+token.length;
    }
    return {text:text+template.slice(pos),parts};
  }

  // В поле видны итоговые числа. Возвращаем маркеры только на их места,
  // сохраняя переносы и авторскую фразу. Применяем всю правку либо ничего.
  function decode(book,f,parts,input){
    if(/[{}]/.test(input))return {error:'Введите обычный текст без фигурных скобок.'};
    const values={};
    if(f.kind==='name'||!parts.length)return {template:input,values};
    let pos=0,template='';
    for(const part of parts){
      const previous=pos;
      const start=input.slice(pos).search(/\d/);
      if(start<0)return {error:'Верните пропущенное число. Его можно изменить прямо в тексте.'};
      let at=pos+start;
      if(!part.key){
        const digit=part.text.search(/\d/);
        at=digit<0?input.indexOf(part.text,pos):at-digit;
        if(at<pos||!input.startsWith(part.text,at)||(/^\d+$/.test(part.text)&&/\d/.test(input[at+part.text.length]||'')))
          return {error:'«'+part.text+'» задано правилами игры. Сохраните эту часть текста.'};
        pos=at+part.text.length;
      }else{
        const digits=input.slice(at).match(/^\d+/)[0];
        const field=book.fields[part.key],amount=Number(digits);
        const value=(amount-part.offset)/part.factor;
        if(/[-−]$/.test(input.slice(0,at))||/^[.,]\d/.test(input.slice(at+digits.length)))
          return {error:'Укажите целое число без знака минус.'};
        if(validate(field,value)){
          const range=(field.min*part.factor+part.offset)+'–'+(field.max*part.factor+part.offset);
          return {error:'«'+field.label+'». Здесь допустимы числа '+range+(part.factor>1?' с шагом '+part.factor:'')+'.'};
        }
        if(Object.hasOwn(values,part.key)&&values[part.key]!==value)
          return {error:'Для «'+field.label+'» укажите одинаковые числа.'};
        values[part.key]=value;
        pos=at+digits.length;
        if(part.token==='{3}'){
          // Согласование «сердце / сердца / сердец» делает игровая подстановка.
          const forms=[part.text,RankText.ward(amount,book.texts||{})].map(s=>s.replace(/^\d+/,''));
          const suffix=forms.find(s=>input.startsWith(s,pos));
          if(suffix===undefined)return {error:'Оставьте подпись синих сердец. Форма меняется автоматически.'};
          pos+=suffix.length;
        }
      }
      template+=input.slice(previous,at)+part.token;
    }
    if(/\d/.test(input.slice(pos)))return {error:'Лишнее число. Сохраните количество и порядок связанных чисел.'};
    return {template:template+input.slice(pos),values};
  }

  function draft(book,previous={}){
    const edits=Object.create(null),owners=Object.create(null);
    for(const [id,rows] of Object.entries(book.ranks))rows.forEach((row,i)=>{
      for(const key of row.fields)(owners[key]??=[]).push({id,i});
    });
    function set(key,value,base=book.fields[key].value){
      if(value===book.fields[key].value)delete edits[key];
      else edits[key]={value,base};
    }
    for(const [key,e] of Object.entries(previous)){
      const text=owners[key]&&isText(book.fields[key]);
      if(!owners[key]||!e||(text?typeof e.base!=='string'||typeof e.value!=='string':
        !Number.isInteger(e.base)||(e.value!==''&&!Number.isFinite(e.value))))throw Error('Набор параметров изменился. Проверьте версию карты.');
      if(text&&typeof e.input==='string'&&typeof e.error==='string'&&e.error)edits[key]=e;
      else set(key,e.value,e.base);
    }
    const current=key=>edits[key]?.value??book.fields[key].value;
    const problem=key=>edits[key]?.error||validate(book.fields[key],current(key));
    const invalid=key=>!!problem(key);
    const conflict=key=>!!edits[key]&&edits[key].base!==book.fields[key].value;
    function changes(){
      return Object.fromEntries(Object.keys(edits).filter(k=>!invalid(k)).map(k=>[k,current(k)]));
    }
    function view(id,i,key,original=false){
      const get=k=>original||validate(book.fields[k],current(k))?book.fields[k].value:current(k);
      const info=layout(book,id,i,key,get);
      if(!original&&edits[key]?.error)info.text=edits[key].input;
      return info;
    }
    function editText(id,i,key,input){
      const f=book.fields[key];
      const {parts}=view(id,i,key);
      const {error,template,values}=decode(book,f,parts,input);
      const message=error||validate(f,template);
      if(message){
        edits[key]={value:current(key),base:edits[key]?.base??f.value,input,error:message};
        return;
      }
      set(key,template);
      for(const [k,n] of Object.entries(values))if(current(k)!==n)set(k,n);
    }
    return {book,edits,owners,set,current,invalid,problem,conflict,changes,view,editText};
  }
  return {apply,draft,isText};
})();
