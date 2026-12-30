// Run with Node.js, Playwright and locally installed Chrome. Network disabled.
// Optional arguments are the book folder and the output folder.
const { chromium } = require('playwright');
const fs = require('node:fs');
const path = require('node:path');
const {pathToFileURL}=require('node:url');
const assert=require('node:assert/strict');
async function inspect(){
  const dir=path.resolve(process.argv[2]||'docs/Reach'), out=path.resolve(process.argv[3]||'Logs/ReachBook');
  fs.mkdirSync(out,{recursive:true});
  const browser=await chromium.launch({channel:'chrome',headless:true,args:['--mute-audio','--disable-background-networking']});
  const errors=[];
  try{
    const page=await browser.newPage({viewport:{width:1440,height:960},offline:true});
    page.setDefaultTimeout(8000);
    page.on('pageerror',e=>errors.push(e.message));
    page.on('console',m=>{if(m.type()==='error')errors.push(m.text())});
    page.on('request',r=>{if(!r.url().startsWith('file:')) errors.push('external resource '+r.url())});
    // The user must keep their existing clipboard during automated testing.
    await page.addInitScript(()=>Object.defineProperty(navigator,'clipboard',{value:{
      writeText:async text=>{window.testCopy=text}
    }}));
    await page.goto(pathToFileURL(path.join(dir,'index.html')).href);
    await page.waitForFunction(()=>document.getElementById('code').value.startsWith('R41/')&&document.getElementById('reel').readyState>=1);
    assert.deepEqual(errors,[]);
    const el=selector=>page.locator(selector);
    async function shot(target,file) {
      const capture={path:path.join(out,file+'.png'),animations:'disabled'};
      if(target)await el(target).screenshot(capture);else await page.screenshot(capture);
    }
    const boot=await page.evaluate(async()=>{
      const images=[...document.images].filter(i=>i.id!=='still');
      for(const im of images)im.loading='eager';
      await Promise.all(images.map(i=>i.decode()));
      const film=document.querySelector('#reel');
      return {images:images.length,seconds:film.duration,width:film.videoWidth,height:film.videoHeight,
        links:[...document.links].filter(a=>a.getAttribute('href').includes('.')).map(a=>a.getAttribute('href')),
        code:document.getElementById('code').value};
    });
    assert.deepEqual([boot.images,boot.width,boot.height],[41,1920,1080]);assert(Math.abs(boot.seconds-82)<.1);
    assert.equal(boot.code,'R41/-22,84/-45,-94/2244');
    for(const asset of boot.links)assert(fs.statSync(path.resolve(dir,asset)).isFile(),asset);
    await shot(null,'Top');await shot('#chart','Chart');
    const code=()=>el('#code').inputValue();
    const load=async s=>{await el('#code').fill(s);await el('#load').click();return el('#status').innerText();};
    const race=await page.evaluate(()=>{
      const sel=document.getElementById('compare');
      const rows=[];
      for(let i=1;i<sel.options.length;i++){
        sel.selectedIndex=i;sel.dispatchEvent(new Event("change"));
        const value=document.getElementById('race').textContent;
        rows.push([sel.options[i].textContent,value,document.getElementById("via").disabled]);
      }
      return rows;
    });
    assert.equal(race.length,23);
    assert.match(await el('#range').innerText(),/参考行军 185 米/);
    assert.match(race[14][1],/我方 48 米.*对手 155 米/);
    assert.match(race[21][1],/我方 89 米.*对手 202 米/);
    for(const [key,row,disabled] of race){
      assert(disabled&&row.startsWith(key)&&/我方 [1-9]\d* 米.*对手 [1-9]\d* 米/.test(row),key+' '+row);
    }
    await el('#compare').selectOption({index:15});await shot('.board','Contest');
    assert.equal(await code(),boot.code);
    await el('#compare').selectOption({index:0});assert(await el('#via').isEnabled());
    await page.evaluate(()=>document.getElementById("surface").scrollIntoView({block:"center"}));
    const sheet=await el('#surface').boundingBox();
    const tower=await page.evaluate(()=>window.tidalReach.towers[1]);
    await page.mouse.move(sheet.x+(tower[0]/350+.5)*sheet.width,sheet.y+(.5-tower[1]/280)*sheet.height);
    assert.match(await el('#inspector').innerText(),/中继塔 B.*我方.*对手/);
    await page.mouse.move(4,10);assert(await el("#via").isEnabled());
    const cases=await page.evaluate(()=>{
      const $=id=>document.getElementById(id);
      const values=[];
      for(const b of document.querySelectorAll('[data-case]')){
        b.click();values.push({code:$('code').value,range:$('range').textContent,rule:$('rule').selectedIndex,force:$('force').disabled,size:$('size').disabled});
      }
      return values;
    });
    assert.equal(cases.length,8);assert(cases[2].force&&cases[2].size&&!cases[4].force&&cases[4].size);
    assert(cases[1].range.startsWith('同岸'));assert(cases[0].range.startsWith('隔河'));
    assert(cases[5].range.startsWith('隔河')&&cases[6].range.startsWith('同岸')&&cases[7].range.startsWith('隔河'));
    for(const c of cases.slice(5)){
      const [a,b]=decode(c.code);
      assert.equal(a[0],b[0]);assert(a[1]<b[1]);
    }
    assert.equal(gap(cases[7].code),76);
    for(const c of cases){assert.match(await load(c.code),/已载入/);assert.equal(await code(),c.code)}
    // Fixed home near the edge of a distance filter. The matching set can
    // contain just one site among 17,007, so repeated blind draws can miss it.
    for(const [style,home,unique,empty,twins,one,two] of [
      [3,'-4,-109','130,89','-3,-108','-3,-109','130,89','-134,90'],
      [2,'92,-121','136,38','83,-127','80,-125','14,26','16,27']
    ]) {
      const pair=(x,y)=>'R41/'+x+'/'+y+'/12832';
      const begin=pair(home,'-22,84');
      assert.match(await load(begin),/已载入/);
      await el('#draw').selectOption({index:style});assert.equal(await code(),begin);
      assert.match(await el('#status').innerText(),/共 1 个对手/);
      await el('[data-side="1"]').click();await el('#eligible').check();
      await shot('.board','Rival'+style);
      assert.equal(await code(),begin);
      await el('[data-side="0"]').click();await el('#eligible').uncheck();
      await el('#opponent').click();assert.equal(await code(),pair(home,unique));
      await el('#surface').focus();await page.keyboard.press('Digit9');
      assert.equal(await code(),pair(home,unique));assert.match(await el('#status').innerText(),/唯一/);
      const noMatch=pair(empty,'-22,84');assert.match(await load(noMatch),/已载入/);
      await el('#opponent').click();assert.equal(await code(),noMatch);assert.match(await el('#status').innerText(),/没有/);
      assert.match(await load(pair(twins,one)),/已载入/);
      await el('#opponent').click();assert.equal(await code(),pair(twins,two));
      assert.match(await el('#status').innerText(),/共 2 个对手/);
      await el('#opponent').click();assert.equal(await code(),pair(twins,one));
    }
    await el('#draw').selectOption({index:0});
    for(const bad of ['R41/0,0/0,0/1211','R41/113,78/10,-52/3212','R41/-122,76/-109,-5/12830','R41/900,-2/-20,-12/1111','R41/1,150/120,-63/2211','R41/113,78/10,-52/3221','R41/113,78/10,-52/32112']){
      assert.match(await load(bad),/无效/);
    }
    await load(boot.code);
    await el('#surface').focus();await page.keyboard.press('Digit1');await page.keyboard.press('Shift+Digit2');
    assert.equal(await code(),'R41/-122,76/-109,-5/2244');
    await page.keyboard.press('Digit0');assert.equal(await code(),'R41/-109,-5/-122,76/2244');
    await page.keyboard.press('Digit1');assert.match(await el('#status').innerText(),/移开/);
    function decode(s){const [_id,a,b,settings]=s.split('/');return [a.split(',').map(Number),b.split(',').map(Number),settings];}
    function gap(s){const [a,b]=decode(s);return Math.hypot(a[0]-b[0],a[1]-b[1]);}
    assert(gap(await code())>=76);
    await load(boot.code);
    await el('#surface').scrollIntoViewIfNeeded();
    const rect=await el('#surface').boundingBox();
    const xy=(x,y)=>[rect.x+(x+175)/350*rect.width,rect.y+(140-y)/280*rect.height];
    await page.mouse.click(...xy(113,78));await page.mouse.click(...xy(10,-52),{button:'right'});
    assert.equal(await code(),'R41/113,78/10,-52/2244');
    await page.mouse.move(...xy(113,78));await page.mouse.down();await page.mouse.move(...xy(-122,76),{steps:9});await page.mouse.up();
    assert.equal(await code(),'R41/-122,76/10,-52/2244');
    await el('[data-side="2"]').click();await el('#eligible').check();
    await el('#surface').focus();await page.keyboard.press('Digit2');await page.keyboard.press('Digit3');
    assert.match(await el('#posts').innerText(),/1840/);assert.equal(await code(),'R41/-122,76/10,-52/2244');
    await shot('.board','Expansion');
    const objective=el('#spread');
    await el('#spread summary').click();
    const ranks=el('#distances button');
    await ranks.first().waitFor({state:'visible'});
    assert.equal(await ranks.count(),11);
    const order=async (metric)=> {
      const rows=await ranks.evaluateAll(list=>list.map(r=>[r.dataset.target,...Array.from(r.querySelectorAll('.numbers span'),x=>parseInt(x.textContent,10))]));
      const values=rows.map(([,a,b])=>metric(a,b));
      assert.deepEqual(values,values.slice().sort((a,b)=>a-b));
    };
    await order(a=>a);
    await el('[data-rank="even"]').click();await order((a,b)=>Math.abs(b-a));
    await el('[data-rank="lead"]').click();await order((a,b)=>a-b);
    await el('#strategic').uncheck();
    assert.equal(await ranks.count(),23);
    await el('#strategic').check();
    await shot('#spread','Approach');
    await el('[data-target="24"]').click();
    assert.match(await el('#race').innerText(),/规划前哨 1.*我方.*对手/);
    assert.equal(await el('#compare').evaluate(s=>s.selectedIndex),24);
    assert.equal(await code(),'R41/-122,76/10,-52/2244');
    await el('#spread summary').click();
    await el('#undo').click();assert.match(await el('#posts').innerText(),/920/);
    await el('#clean').click();assert(await el('#clean').isDisabled());
    assert.equal(await el('#compare').evaluate(s=>s.selectedIndex),0);
    assert(!(await objective.evaluate(d=>d.open)));
    await el('[data-side="0"]').click();await el('#eligible').uncheck();
    const samples=await page.evaluate(()=>{
      const $=id=>document.getElementById(id),runs=[],routes=[];
      for(let i=1;i<=10;i++){
        $('via').selectedIndex=i;$('via').dispatchEvent(new Event('change'));
        routes.push([$('range').textContent,$('pathNote').textContent]);
      }
      $('via').selectedIndex=0;$('via').dispatchEvent(new Event('change'));
      for(let i=0;i<100;i++){
        $('draw').selectedIndex=i%4;
        $('rule').selectedIndex=Math.floor(i/4)%4;
        $('rule').dispatchEvent(new Event('change'));
        if(!$('size').disabled)$('size').selectedIndex=i%8;
        if(!$('force').disabled){$('force').selectedIndex=i%4;$('enemy').selectedIndex=i%5;}
        $('level').selectedIndex=i%3;
        $('both').click();
        runs.push([$('code').value,$('range').textContent,$('status').textContent]);
      }
      return {routes,runs};
    });
    samples.routes.forEach(([distance,crossings],i)=>{
      assert(!distance.includes('未通'),distance);
      assert(crossings.includes(String(i+1).padStart(2,'0')),crossings);
    });
    samples.runs.forEach(([s,d,r],i)=>{
      assert.match(r,/已按/);const x=gap(s);assert(x>=76&&!d.includes('未通'));
      if(i%4===1)assert(d.startsWith('同岸')&&x<=137);
      if(i%4===2)assert(d.startsWith('隔河')&&x<=165);
      if(i%4===3)assert(x>=238);
    });
    fs.writeFileSync(path.join(out,'Openings.txt'),cases.map(c=>c.code).concat(samples.runs.map(c=>c[0])).join('\n')+'\n');
    await load(boot.code);
    await el('#copy').click();
    assert.equal(await page.evaluate(()=>window.testCopy),boot.code);
    assert.match(await el('#status').innerText(),/已复制/);
    await el('.chapters button').nth(6).click();
    await page.waitForFunction(()=>document.getElementById('reel').currentTime>=57&&document.getElementById('reel').readyState>=2);
    await page.evaluate(()=>document.querySelector('video').pause());
    await shot('#film','Film');
    await el('.filters button').nth(3).click();
    await el('.photos button').first().click();assert(await el('dialog').isVisible());
    await page.keyboard.press('ArrowRight');assert.match(await el('#still').getAttribute('src'),/Routes/);
    await page.keyboard.press('Escape');assert(!await el('dialog').isVisible());
    await el('#spread summary').click();
    await ranks.first().waitFor({state:'visible'});
    for(const w of [1920,1366,1152,960,820,700,540,390,320]){
      await page.setViewportSize({width:w,height:860});
      await page.evaluate(()=>window.scrollTo(0,0));
      const overflowing=await page.evaluate(()=>[...document.querySelectorAll('body,main,.board,nav,.plan,.settings,button,h2,#status,.orders article')].filter(e=>e.scrollWidth>e.clientWidth+1).map(e=>e.id||e.textContent.slice(0,16)));
      assert.deepEqual(overflowing,[],String(w)+' overflow '+overflowing);
      if([960,390].includes(w)){await shot(null,'Top'+w);await shot('.board','Board'+w);await shot('#spread','Approach'+w);}
    }
    console.log({boot, destinations:race.length,cases:cases.map(c=>c.code), routes:samples.routes.length, samples:samples.runs.length, errors});
    assert.deepEqual(errors,[]);
  } finally {await browser.close();}
}
inspect().catch(err=>{console.error(err);process.exitCode=1});
