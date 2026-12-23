// The same floor, stats, rewards and scenarios are used for each layout.
const stage = document.querySelector("#game");
const viewport = document.querySelector("main");
const url = new URL(location.href);
const scenes = ["battle", "reward", "class", "tasks"];
const gold = [1,2,3].includes(+url.searchParams.get("gold"));
if (gold) {
    document.body.classList.add("compare-gold");
    document.querySelector("#variants").innerHTML =
        ["Резные щиты","Знамёна","Чертог"].map((title,i) =>
            `<button data-version="${i+1}">${i+1} · ${title}</button>`).join("");
}
const state = {
    version: gold ? +url.searchParams.get("gold") : [1,2,3].includes(+url.searchParams.get("v")) ? +url.searchParams.get("v") : 1,
    scene: scenes.includes(url.searchParams.get("scene")) ? url.searchParams.get("scene") : "battle",
    action: 0
};
if (url.searchParams.get("clean") === "1") document.body.classList.add("clean");

const rewards = [
    ["water", "Защита", "Оберег", "ward", "−1 к урону по тебе", "Только первый удар."],
    ["leaf", "Ловкость", "Рывок", "boot", "1 шаг без ответа", "Враги пропустят ход."],
    ["fire", "Урон", "Натиск", "chop", "+3 к первой атаке", "+1 сердце за первую победу."]
];
const paths = [
    ["fire", "Урон", "Берсерк", "berserker", "+3 сердца", "Бьёт сразу двух врагов вблизи. Если убьёт обоих за удар, вернёт 2 сердца.", "Урон по игроку УДВОЕН"],
    ["water", "Защита", "Страж", "guardian", "+2 сердца", "Может отбить один удар ценой щита. При ранении отвечает ударом."],
    ["leaf", "Дальность", "Метатель", "thrower", "Бросок на 3 клетки", "При ожидании возвращает топор."]
];
const actions = [
    ["leaf", "Шаг", "boot", "Выбери соседнюю клетку"],
    ["fire", "Удар", "chop", "Выбери врага рядом"],
    ["water", "Бросок", "flight", "Выбери цель в двух клетках"],
    ["violet", "Ждать", "sand", "Враги сделают ход"]
];
const quests = [
    ["guardian", "Отбей 4 удара", 2, 4],
    ["disc", "Подбери щит 2 раза", 1, 2],
    ["chop", "Победи 60 врагов", 7, 60]
];
const atlases = {
    Objects: [1254, 1254], Cast: [1536, 1024], Paths: [1536, 1024], Landscape: [1254, 1254]
};
// Top-left coordinates in the original PNGs (Unity rectangles start at the bottom).
const sprites = {
    tile: ["Objects", 41, 64, 358, 314], pit: ["Objects", 448, 63, 357, 315],
    axe: ["Objects", 132, 454, 232, 361], heart: ["Objects", 857, 892, 348, 306],
    scroll: ["Objects", 442, 918, 369, 275],
    power: ["Landscape", 673, 56, 534, 534], armour: ["Landscape", 51, 665, 534, 552],
    crate: ["Landscape", 60, 51, 533, 541],
    warrior: ["Cast", 1095, 36, 394, 434], archer: ["Cast", 21, 556, 436, 419],
    young: ["Cast", 20, 21, 462, 450], knight: ["Paths", 503, 12, 483, 489],
    berserker: ["Paths", 15, 515, 482, 492], guardian: ["Paths", 523, 515, 483, 495],
    thrower: ["Paths", 1030, 515, 484, 493], disc: ["Paths", 510, 199, 239, 251]
};
function icon(name) {
    if (!sprites[name]) {
        return `<svg aria-hidden="true" class="icon ${name}"><use href="#${name}"/></svg>`;
    }
    const [sheet, x, y, w, h] = sprites[name];
    const [width, height] = atlases[sheet];
    return `<span aria-hidden="true" class="icon ${name}" style="background-image:url(../../../Assets/Resources/Saga/${sheet}.png);
        background-size:${width/w*100}% ${height/h*100}%;
        background-position:${x/(width-w)*100}% ${y/(height-h)*100}%"></span>`;
}

function shimmer() {
    return `<i class="current" aria-hidden="true"></i><i class="spark" aria-hidden="true">${icon("mark")}</i>`;
}

function cells(intro) {
    const pits = new Set(["0,3", "2,6", "3,3", "4,1", "5,2", "6,6", "7,3", "7,6", "8,0", "9,3", "10,5"]);
    const objects = intro
        ? {"3,6":"young", "5,4":"warrior", "8,3":"warrior", "7,6":"crate"}
        : {"4,5":"knight", "6,1":"archer", "5,5":"warrior", "6,4":"power", "2,4":"crate"};
    let field = "";
    for (let x = 0; x < 11; x++) {
        for (let y = 0; y < 8; y++) {
            const key = x + "," + y;
            const actor = objects[key];
            const pit = !intro && pits.has(key);
            const player = actor === "knight" || actor === "young";
            const enemy = actor === "warrior" || actor === "archer";
            const near = ["3,5", "3,6", "4,4", "4,6", "5,5", "5,6"].includes(key);
            const target = enemy && near;
            const tile = pit ? "pit" : "tile";
            field += `<div class="hex ${player ? "hero" : enemy ? "foe" : ""} ${near && !actor ? "reachable" : ""} ${target ? "target" : ""} ${actor === "crate" ? "breakable" : ""}"
                style="left:${294 + 69.2*x}px; top:${154 + y*59.7 - (x%2)*29.85}px">
                ${icon(tile)}
                ${actor ? `<div class="figure">${icon(actor)}${player ? icon("axe") : ""}</div>` : ""}
                ${enemy ? `<div class="badge">${icon("heart")}1<b>I</b>${icon("blade")}1</div>` : ""}
            </div>`;
        }
    }
    return field;
}

function profile(intro) {
    const hearts = intro ? 5 : 7;
    const heartRow = Array.from({length:hearts}, (_,i) => `<span class="${i>4?"empty":""}">${icon("heart")}</span>`).join("");
    return `<div class="profile">${icon(intro ? "young" : "guardian")}<div class="vital">
        <strong>${intro ? "Викинг" : "Страж"}</strong>
        <span class="meter"><span class="hearts">${heartRow}</span><b>5/${hearts}</b></span>
    </div></div>`;
}

function stats(intro) {
    const values = intro ? [["blade", "Урон", "1", "fire"]] : [
        ["blade", "Урон", "4", "fire"], ["disc", "Блок", "2/2", "water"],
        ["power", "Сила", "×1", "fire"], ["armour", "Щит", "×1", "water"]
    ];
    return `<div class="stats">${values.map(([pic,name,amount,color],index) =>
        `<div class="stat ${color}">${icon(pic)}<span>${name}</span><b ${index === 0 ? 'id="damage"' : ''}>${amount}</b></div>`).join("")}</div>`;
}

function tasks(intro) {
    if (gold) return goldTasks(intro);
    const jobs = intro ? [
        ["crate", "Разбей ящик", 0, 1],
        ["axe", "Пройди 3 этажа", 1, 3],
        ["pit", "Дойди до 5-го этажа", 2, 5]
    ] : quests;
    return `<section class="tasks"><h2>${icon("knot")}Задачи${icon("knot")}</h2>
        ${jobs.map(([pic,name,done,count])=>`<div class="mission">
            <div class="progress">${icon(pic)}<span><b>${done}</b> / ${count}</span></div>
            <strong>${name}</strong><i style="--amount:${100*done/count}%"></i>
        </div>`).join("")}
        ${intro ? shimmer() : ""}
    </section>`;
}

function goldTasks(intro) {
    const jobs = intro ? [
        ["crate", "Шагни на ящик", 0, 1, "Руны", "power"],
        ["scroll", "Пройди 3 этажа", 1, 3, "Выбор пути", "guardian"],
        ["pit", "Дойди до 5-го этажа", 2, 5, "+1 на старте", "heart"]
    ] : [
        ["ward", "Отбей 4 удара", 2, 4, "Достижение", "medal"],
        ["disc", "Подбери щит 2 раза", 1, 2, "Достижение", "medal"],
        ["chop", "Победи 60 врагов", 7, 60, "Достижение", "medal"]
    ];
    return `<section class="tasks" ${["reward","class"].includes(state.scene)?"inert":""}>
        <h2>${icon("knot")}Задачи${icon("knot")}</h2>
        ${jobs.map(([pic,name,done,count,prize,mark],i)=>
            `<button class="job ${["leaf","water","fire"][i]}" data-job="${i}" aria-pressed="false"
                aria-label="${name}. ${done} из ${count}. ${prize}. Показать выполнение задачи."
                style="--ratio:${done/count}">
                <span class="crest">${icon(pic)}${icon("done")}</span>
                <strong>${name}</strong>
                <span class="score"><b>${done}</b><b>${count}</b> / ${count}</span>
                <span class="track"></span>
                <span class="prize">${icon("lock")}${icon(mark)}<span>${prize}</span></span>
                ${icon("mark")}
            </button>`).join("")}
        ${intro ? shimmer() : ""}
    </section>`;
}

function actionTray(intro) {
    const visibleActions = intro ? [0,1,3] : [0,1,2,3];
    return `<div class="actions">${visibleActions.map(index=>{
        const [color,name,pic] = actions[index];
        return `<button type="button" class="action ${color}" data-action="${index}" aria-pressed="${index===state.action}">
            <span class="inset"></span><span class="art">${icon(pic)}</span><strong>${name}</strong>${shimmer()}
        </button>`;
    }).join("")}</div><div class="cue" aria-live="polite">${actions[state.action][3]}</div>`;
}

function selection(pathsOpen) {
    const cards = pathsOpen ? paths : rewards;
    const heading = pathsOpen ? "Выбери свой путь" : "Выбери одну награду";
    const sub = pathsOpen ? "Топор получит +1 к урону" : "Бонус действует на следующем этаже";
    return `<section class="choice ${pathsOpen?"paths":"rewards"}" role="dialog" aria-labelledby="heading">
        <h1 id="heading">${icon("knot")}${heading}${icon("knot")}</h1>
        <div class="subtitle">${sub}</div><div class="cards">
        ${cards.map(([color,tag,title,pic,big,description,risk],i)=>
            `<button class="option ${color}" data-option="${i}" aria-pressed="false">
                <span class="panel"></span>
                <span class="symbol"><i></i>${icon(pic)}</span>
                <span class="label">${tag}</span><strong class="name">${title}</strong>
                <span class="effect">${big}</span><span class="detail">${description}</span>
                ${risk ? `<span class="risk">${risk}</span>` : ""}
                <span class="take">Выбрать</span>${shimmer()}
            </button>`
        ).join("")}</div></section>`;
}

function tutorial() {
    return `<section class="tip" role="dialog" aria-labelledby="tip-title">
        <h1 id="tip-title">Твои задачи</h1>
        <p>Выполняй их, чтобы<br>открывать награды.</p>
        <button data-scene="battle">Понятно</button>
        <svg aria-hidden="true" class="pointer" viewBox="0 0 120 62">
            <path d="M3 25Q41 17 75 28L64 6l51 24-51 26 11-20Q49 24 3 35z" fill="url(#gold)" stroke="#fff4b1" stroke-width="3"/>
        </svg>
    </section>`;
}

function draw() {
    const intro = state.scene === "tasks";
    const choosing = state.scene === "reward" || state.scene === "class";
    stage.className = (gold ? "v1 gold" : "v") + state.version + " " + (intro ? "tutorial" : state.scene);
    stage.dataset.mode = state.action;
    stage.innerHTML = `<div class="world"><div class="ground">${cells(intro)}</div></div>
        <div class="noise"></div>
        <div class="hud" ${state.scene !== "battle" ? "inert" : ""}>
            ${profile(intro)}
            <div class="floor">${icon("knot")}Этаж <b>${intro?2:5}</b>${icon("knot")}</div>
            <button type="button" class="menu" aria-label="Сцены макета" aria-expanded="false"><i></i>Меню</button>
            ${stats(intro)}${actionTray(intro)}
        </div>
        ${tasks(intro)}
        ${intro ? tutorial() : choosing ? selection(state.scene==="class") : ""}
        <div class="popup" hidden><button data-scene="reward">Награда</button>
        <button data-scene="class">Класс</button><button data-scene="tasks">Задачи</button></div>`;
    document.querySelectorAll("header button").forEach(button=>{
        button.setAttribute("aria-pressed",button.dataset.version === String(state.version) || button.dataset.scene === state.scene);
    });
    if (choosing) highlight(stage.querySelector(".option"));
}

function highlight(card) {
    stage.querySelectorAll(".option").forEach(item=>item.classList.toggle("highlight",item===card));
}

function switchTo(data) {
    if (data.version) state.version = +data.version;
    if (data.scene) {
        state.scene = data.scene;
        state.action = 0;
    }
    url.searchParams.set(gold?"gold":"v",state.version);
    url.searchParams.set("scene",state.scene);
    if (location.protocol !== "file:") history.replaceState(null,"",url);
    draw();
}

function act(index) {
    state.action = index;
    stage.dataset.mode = index;
    stage.querySelectorAll(".action").forEach(button=>button.setAttribute("aria-pressed",+button.dataset.action===index));
    stage.querySelector("#damage").textContent = index === 2 ? 5 : 4;
    stage.querySelector(".cue").textContent = actions[index][3];
}

function select(card) {
    highlight(card);
    stage.querySelectorAll(".option").forEach(button=>{
        button.setAttribute("aria-pressed",button===card);
        button.querySelector(".take").textContent = button === card ? "Выбрано" : "Выбрать";
    });
}

document.addEventListener("click", event=>{
    const button = event.target.closest("button");
    if (!button) return;
    if (button.dataset.version || button.dataset.scene) switchTo(button.dataset);
    else if (button.dataset.job) button.setAttribute("aria-pressed",button.getAttribute("aria-pressed") !== "true");
    else if (button.dataset.action) act(+button.dataset.action);
    else if (button.dataset.option) select(button);
    else if (button.classList.contains("menu")) {
        const popup = stage.querySelector(".popup");
        popup.hidden = !popup.hidden;
        button.setAttribute("aria-expanded",!popup.hidden);
    }
});
for (const name of ["pointerover","focusin"]) {
    stage.addEventListener(name, event=>{
        const card = event.target.closest(".option");
        if (card) highlight(card);
    });
}
document.addEventListener("keydown",event=>{
    if (["1","2","3"].includes(event.key)) switchTo({version:event.key});
    if (event.key === "Escape") switchTo({scene:"battle"});
});
function fit() {
    const scale = Math.min(viewport.clientWidth / 1280,viewport.clientHeight / 720);
    stage.style.transform = "translate(-50%, -50%) scale(" + scale + ")";
}
window.addEventListener("resize",fit);
draw();
fit();
