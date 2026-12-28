'use strict';

// Повторное применение к исходным строкам делает откат таким же, как загрузку книги.
const Tuning=(()=>{
  const weights=['common','unusual','rare','epic','legendary'];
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
        const parameters=ExpeditionData.feats[id]?.[i];
        if(parameters){
          for(const key of Object.keys(parameters))parameters[key]=row[key];
        }
        const text=RankText.format(talent,i,row,values);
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
