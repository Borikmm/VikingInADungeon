// Executed in the project's ignored work directory by sync.py.
import { FileBlob, SpreadsheetFile, Workbook } from "@oai/artifact-tool";
import { readFile, mkdir, writeFile } from "node:fs/promises";
import assert from "node:assert/strict";
import path from "node:path";

const { catalog, copies, render } = JSON.parse(await readFile(process.argv[2], "utf8"));
const output = path.dirname(process.argv[2]);
const previewDir = path.join(output, "preview");
if (render) await mkdir(previewDir, { recursive: true });

function format(sheet, matrix, widths, title, tableIndex) {
  const count = matrix.length, columns = matrix[0].length;
  const block = sheet.getRangeByIndexes(0, 0, count, columns);
  block.values = matrix;
  block.format.font = { name: "Calibri", size: 10, color: "#203749" };
  block.format.verticalAlignment = "center";
  block.format.wrapText = true;
  block.format.rowHeight = 32;
  widths.forEach((value,i) => {sheet.getCell(0,i).format.columnWidth = value});
  if (title) {
    const translation = sheet.getRangeByIndexes(1, 3, count-1, columns-3);
    translation.format.font.color = "#144C9D";
    translation.format.fill = "#FFFAE5";
  }
  for (let i=1;i<count;i++) {
    const lines = Math.max(...matrix[i].map((s, j) => String(s ?? "").split("\n")
      .reduce((n,line)=>n+Math.max(1,Math.ceil(line.length / (0.82 * widths[j]))),0)));
    if (lines!==2) sheet.getCell(i,0).format.rowHeight = Math.min(405, 16 * lines + 6);
  }
  const header = sheet.getRangeByIndexes(0,0,1,columns);
  header.format = {fill:"#164A58", font:{name:"Calibri",size:10,bold:true,color:"#FFFFFF"},
    horizontalAlignment:"center", verticalAlignment:"center", wrapText:true, rowHeight:38};
  sheet.freezePanes.freezeRows(1);
  const table = sheet.tables.add(block, true, "Records" + tableIndex);
  table.showFilterButton = true;
  table.style = "TableStyleLight1";
}

async function build(filename, sheets) {
  const book = Workbook.create({defaultFont:"Calibri"});
  for(const entry of sheets) book.worksheets.add(entry.name);
  for(const [i,entry] of sheets.entries()) {
    const sheet=book.worksheets.getItem(entry.name);
    format(sheet,entry.rows,entry.widths,entry.name==="Переводы",i);
    for(const [cell, formula] of Object.entries(entry.formulas ?? {}))
      sheet.getRange(cell).formulas=[["="+formula]];
  }
  book.recalculate();
  const file=path.join(output,filename);
  await (await SpreadsheetFile.exportXlsx(book)).save(file);
  const check=await SpreadsheetFile.importXlsx(await FileBlob.load(file));
  for (const [i,entry] of sheets.entries()) {
    const sheet=check.worksheets.getItemAt(i);
    assert.equal(sheet.name,entry.name);
    const rows = entry.rows;
    const block=sheet.getRangeByIndexes(0,0,rows.length,rows[0].length);
    const actual=block.values, formulas=block.formulas;
    for(const [r,row] of rows.entries()) for(const [c,value] of row.entries()) {
      const address=String.fromCharCode(65+c)+(r+1);
      const f=entry.formulas?.[address];
      if(f) assert.equal(formulas[r][c], "="+f,entry.name+" "+address);
      else assert.equal(actual[r][c]??null, value,entry.name+" "+address);
    }
    if(render) {
      const png=await check.render({sheetName:sheet.name,range:"A1:"+String.fromCharCode(64+Math.min(5,rows[0].length))+Math.min(5,rows.length),scale:0.72,format:"png"});
      await writeFile(path.join(previewDir,filename+"-"+i+".png"),new Uint8Array(await png.arrayBuffer()));
    }
  }
  console.log(filename, sheets.length, "verified");
}
if(catalog) await build("Translations.xlsx", [catalog]);
for(const [name, sheets] of Object.entries(copies??{})) await build(name,sheets);
