const $ = selector => document.querySelector(selector);
const dialog = $('dialog'), tip = $('aside');
const presets = [
  {name:'First steps',hp:112,sp:100,gold:10,perks:[],items:[],wave:1,kills:0,xp:0},
  {name:'Moonrise',hp:75,sp:100,gold:60,perks:[0,1],items:[3,4],wave:2,kills:14,xp:33},
  {name:'Last stand',hp:12,sp:0,gold:126,perks:[0,1,2],items:[3,4,5],wave:3,kills:26,xp:47}
];
const relics = [
 ['Wide Swing','A wider arc catches enemies at the edge of a sword swing.'],
 ['Vampirism','Recover health on melee hits.'],
 ['Multi Shot','Fire additional arrows at nearby targets.'],
 ['Winged Boots','Light footwear that improves movement speed.'],
 ['Emerald Heart','A protective charm that raises maximum health.'],
 ['Dusk Tonic','A draught that hastens stamina recovery.']
];
const symbols = [
 'M5 19L16 8M8 12l5 5M10 10l8-8h4v4l-8 8M3 17l4 4',
 'M5 2h14M5 22h14M7 2v5l10 10v5M17 2v5L7 17v5',
 'M8 3h9v10l4 4v4H3v-4l6-4zM4 18h16M7 7h11'
];
let build=1, showStatus=true, timer;
function meters(hp,sp){
 return [[hp,112,'♥','#ef555d','Health'],[sp,100,'ϟ','#58d8ac','Stamina']].map(([value,max,icon,color,label]) =>
 '<div class="meter" aria-label="'+label+'"><b style="color:'+color+'">'+icon+'</b><div class="track"><i style="background:'+color+';width:'+100*value/max+'%"></i></div><span>'+value+' / '+max+'</span></div>').join('');
}
function tile(i){
 const [label,desc]=relics[i];
 const button=document.createElement('button');
 button.className='tile';
 button.setAttribute('aria-label',label);
 button.innerHTML='<span class="slot" style="--pos:'+i%3*50+'% '+Math.floor(i/3)*100+'%">'+(build===2&&i<2?'<em>×2</em>':'')+'</span>'+(i<3&&build!==2?label:'');
 function reveal(){
  const r=button.getBoundingClientRect(),box=$('main').getBoundingClientRect();
  tip.textContent=label+' — '+desc;
  tip.hidden=false;
  tip.style.left=Math.min(box.width-tip.offsetWidth-8,r.left-box.left)+'px';
  tip.style.top=(r.top-box.top-tip.offsetHeight-8)+'px';
 }
 button.onfocus=button.onmouseenter=button.onclick=reveal;
 button.onblur=button.onmouseleave=()=>tip.hidden=true;
 return button;
}
function render(){
 const s=presets[build];
 tip.hidden=true;
 $('#state').textContent=s.name;
 $('#vitals').innerHTML=$('#bars').innerHTML=meters(s.hp,s.sp);
 document.querySelectorAll('.money').forEach(el=>el.textContent=s.gold);
 $('#stats').innerHTML=['Melee damage','Attack cooldown','Move speed'].map((label,i)=>
 '<div class="row"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><path d="'+symbols[i]+'"/></svg><span>'+label+'</span>'+[3,'0.8 s',build?7:6][i]+'</div>').join('');
 for(const name of ['items','perks']){
  const line=$('#'+name);
  line.replaceChildren(...s[name].map(tile));
  const count=name==='items'?3:s[name].length||2;
  while(line.childElementCount<count)line.insertAdjacentHTML('beforeend','<span class="slot empty">✧</span>');
 }
 $('#slow').hidden=build!==2||!showStatus;
 $('#wave').innerHTML='<strong>Wave '+s.wave+' / 3</strong>　'+s.kills+' / '+(10+s.wave*10)+' kills<div class="xp">Lv '+[1,3,5][build]+'<div class="track"><i style="width:'+s.xp*2+'%"></i></div>'+s.xp+' / 50</div>';
}
function toggle(){
 tip.hidden=true;
 $('#combat').hidden=!$('#combat').hidden;
 $('#pause').hidden=!$('#combat').hidden;
}
function cycle(n){build=(build+n+3)%3;render()}
$('#next').onclick=()=>cycle(1);
$('#prev').onclick=()=>cycle(-1);
$('#resume').onclick=$('#esc').onclick=toggle;
function openPanel(title,html){
 $('#title').textContent=title;
 $('#body').innerHTML=html;
 dialog.showModal();
}
$('#settings').onclick=()=>{
 openPanel('Preview settings','<label><input type="checkbox" id="status"> Show status effects</label><label>Build <select>'+presets.map(s=>'<option>'+s.name+'</option>').join('')+'</select></label>');
 $('#status').checked=showStatus;
 $('#status').onchange=e=>{showStatus=e.target.checked;render()};
 $('select').selectedIndex=build;
 $('select').onchange=e=>{build=e.target.selectedIndex;render()};
};
$('#back').onclick=()=>dialog.close();
$('#restart').onclick=()=>{
 openPanel('Restart preview?','Reset to the first build.<button class="action primary" id="reset">Restart</button>');
 $('#reset').onclick=()=>{build=0;render();dialog.close();toggle()};
};
$('#give').onclick=()=>{
 openPanel('End this preview?','Your game and saves stay untouched.<button class="action primary" id="end">Give Up</button>');
 $('#end').onclick=()=>openPanel('Run ended','Wave '+presets[build].wave+'　✦　'+presets[build].kills+' kills');
};
$('#dash').onclick=()=>{
 let n=4;
 const b=$('#dash');
 b.disabled=true;
 b.textContent=n;
 timer=setInterval(()=>{
  if($('#combat').hidden)return;
  if(--n)b.textContent=n;
  else {clearInterval(timer);b.innerHTML='<span>Q</span>';b.disabled=false}
 },1000);
};
document.addEventListener('keydown',e=>{
 if(dialog.open||e.repeat)return;
 if(e.key==='Escape')toggle();
 if(e.key==='ArrowRight')cycle(1);
 if(e.key==='ArrowLeft')cycle(-1);
 if(e.code==='KeyQ'&&!$('#combat').hidden)$('#dash').click();
});
if(location.hash==='#danger')build=2;
render();
if(location.hash==='#hud'||location.hash==='#danger')toggle();
