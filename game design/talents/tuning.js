'use strict';

// Повторное применение к исходным строкам делает откат таким же, как загрузку книги.
const Tuning=(()=>{
  const weights=['common','unusual','rare','epic','legendary'];
  function proposed(id,index,row,v){
    if(growth[id]){
      const {step,cap,power}=row;
      growth[id].step[index]=step;
      growth[id].cap[index]=cap;
      growth[id].power[index]=power;
      const noun={one:'убийство',few:'убийства',many:'убийств'}[new Intl.PluralRules('ru').select(step)];
      return {
        effect:`+${power} ${growth[id].unit} за ${step} ${noun}`,
        description:id==='Giant'?'Растут максимум и текущее здоровье. Счётчик работает с момента выбора таланта до конца вылазки.':
          'До конца вылазки растёт урон удара и броска топора. Бонус действует на обе цели взмаха.',
        duration:'Предел на этом ранге +'+cap
      };
    }
    Object.assign(shieldRules[id][index],row);
    if(id==='Call'){
      return {
        effect:row.power?'Дополнительные блоки · +'+row.power:'Возврат за убийство',
        description:'Когда убиваешь врага, упавший щит возвращается к тебе.'+
          (row.power?' С «Оплотом» запас блоков вырастет до '+(v['guardian.strength']+row.power)+'.':''),
        duration:row.uses?'Возвратов за этаж · '+row.uses:'Без ограничений'
      };
    }
    const shots=[row.arrows&&'стрелы лучников',row.magic&&'выстрелы магов'].filter(Boolean).join(' и ');
    return {
      effect:row.barrier?'Щит перекрывает путь':'Щит после каждого блока',
      description:'Каждый блок оставляет на земле отдельный щит. '+
        (shots?'Каждый щит перехватывает '+shots+'. ':'Снаряды пролетают мимо. ')+
        (row.barrier?'Враги обходят щиты.':'Враги могут пройти по ним.'),
      duration:'До конца вылазки'
    };
  }
  function apply(book,changes){
    const values=ExpeditionData.values;
    Object.assign(values,book.values);
    for(const [key,n] of Object.entries(changes))if(book.fields[key].kind==='value')values[key]=n;
    for(const [id,rows] of Object.entries(book.ranks)){
      const talent=byId[id];
      rows.forEach((base,i)=>{
        const row={...base};
        for(const key of base.fields){
          if(Object.hasOwn(changes,key))row[book.fields[key].kind]=changes[key];
        }
        if(ExpeditionData.feats[id]){
          Object.assign(ExpeditionData.feats[id][i],{power:row.power,uses:row.uses});
        }
        const text=talent.planned?proposed(id,i,row,values):RankText.format(talent,i,row,values);
        Object.assign(talent.ranks[i],text,{rarity:classes[row.rarity-1],weight:values['draw.'+weights[row.rarity-1]]});
      });
    }
  }

  // Черновик хранит исходные числа по полям. Независимые изменения в Excel
  // можно принять, совпавшие удалить, конфликтующие нужно явно разрешить.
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
      if(!owners[key]||!e||!Number.isInteger(e.base)||(e.value!==''&&!Number.isFinite(e.value)))throw Error('Набор параметров изменился. Проверьте версию карты.');
      set(key,e.value,e.base);
    }
    const current=key=>edits[key]?.value??book.fields[key].value;
    function invalid(key){
      const f=book.fields[key],n=current(key);
      return !Number.isInteger(n)||n<f.min||n>f.max;
    }
    const conflict=key=>!!edits[key]&&edits[key].base!==book.fields[key].value;
    function changes(){
      return Object.fromEntries(Object.keys(edits).filter(k=>!invalid(k)).map(k=>[k,current(k)]));
    }
    return {book,edits,owners,set,current,invalid,conflict,changes};
  }
  return {apply,draft};
})();
