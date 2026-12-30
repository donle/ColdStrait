// Run with Node.js, Playwright and installed Chrome. Local files only.
// Optional arguments are the handbook folder and an output directory.
const { chromium } = require('playwright');
const fs = require('node:fs');
const path = require('node:path');
const { pathToFileURL } = require('node:url');
const assert = require('node:assert/strict');

async function inspect() {
  const guide = path.resolve(process.argv[2] || 'docs/Estuary');
  const out = path.resolve(process.argv[3] || 'Logs/Guide');
  fs.mkdirSync(out,{recursive:true});
  const browser = await chromium.launch({channel:'chrome',headless:true,args:['--mute-audio','--disable-background-networking']});
  const errors = [];
  try {
    const page = await browser.newPage({viewport:{width:1440,height:945},offline:true});
    page.setDefaultTimeout(8000);
    page.on('pageerror',e=>errors.push(e.message));
    page.on('console',m=>{if(m.type()==='error') errors.push(m.text())});
    await page.goto(pathToFileURL(path.join(guide,'index.html')).href);
    const el = s => page.locator(s);
    const shot = async (id,name) => {
      await el(id).screenshot({path:path.join(out,name+'.png'),animations:'disabled'});
    };
    await page.waitForFunction(()=>window.riverTrials?.runs.length===4 && document.querySelector('#reel').readyState>=1);
    const health = await page.evaluate(async()=>{
      const imgs = [...document.images];
      for(const img of imgs)img.loading='eager';
      await Promise.all(imgs.filter(i=>i.id!=='still').map(i=>i.decode()));
      const film=document.querySelector('video');
      return {images:imgs.length,shapes:window.riverTrials.runs.map(r=>[r.frames,atob(r.tracks).length,r.kinds.length]),
        pdf:document.querySelector('a.card').getAttribute('href'),seconds:film.duration,width:film.videoWidth};
    });
    assert.equal(health.width,1920);assert(Math.abs(health.seconds-64)<.05);
    for(const [n,bytes,ships] of health.shapes){assert.equal(ships,80);assert.equal(bytes,n*ships*5);}
    assert(fs.existsSync(path.join(guide,health.pdf)), 'Missing PDF '+health.pdf);
    for(const width of [1440,1050,820,390,320]){
      await page.setViewportSize({width,height:width>800?945:844});
      const clipped=await page.evaluate(()=>{
        const over=[...document.querySelectorAll('button,section,.map,.teams,dt,dd,summary,main,.frame,.transport,.title,.stat')].filter(
          node=>node.offsetWidth>0&&node.scrollWidth>node.clientWidth+2).map(n=>n.className+' '+n.textContent.trim().slice(0,28));
        if(document.body.scrollWidth>innerWidth+1)over.push('body');
        return over;
      });
      console.log(width,'clipped',JSON.stringify(clipped));
      if(clipped.length)errors.push([width,clipped]);
      if(width===1440||width===390) {
        await page.evaluate(()=>window.scrollTo(0,0));
        await page.screenshot({path:path.join(out,width+'-top.png')});
        await shot('#routes',width+'-map');
        await shot('#orders',width+'-keys');
      }
    }
    await page.setViewportSize({width:1440,height:945});
    for(let mode=0;mode<4;mode++){
      await el('[data-run="'+mode+'"]').click();
      await el('#back').click();
      await el('#play').click();
      await page.waitForFunction(()=>+document.getElementById('scrub').value>.2);
      await el('#play').click();
      await el('#scrub').press('End');
      assert.match(await el('#brief').innerText(),/80 \/ 80/);
      const totals=await page.evaluate(()=>[0,1].map(river=>[...document.querySelectorAll('.stat:not(:first-child)')]
          .reduce((n,row)=>n+(parseInt(row.children[river+1].textContent,10)||0),0)));
      assert.deepEqual(totals,[80,mode===0?0:80]);
      await el('[data-team="4"]').click();
      assert.match(await el('#brief').innerText(),/10 \/ 10/);
      assert(await el('#lens').isVisible());
      assert.match(await el('#radius').innerText(),/第 4 队.+半径 \d+\.\d 米/);
      if(mode===1){
        await el('[data-team="4"]').click();
        assert(!(await el('#lens').isVisible()));
        await el('[data-run="1"]').click();
        await el('[data-team="4"]').click();
        await shot('.map','squad');
        await page.setViewportSize({width:320,height:760});
        await shot('.map','squad-small');
        assert(await el('#radius').evaluate(node=>node.clientHeight<35 && node.scrollWidth<=node.clientWidth+1));
        await page.setViewportSize({width:1440,height:945});
        await el('#scrub').press('End');
        assert.match(await el('#brief').innerText(),/10 \/ 10/);
      }
      console.log(mode,totals.join('/'),await el('#brief').innerText());
    }
    await el('[data-run="2"]').click();
    for(const id of ['relief','veins','trails'])await el('#'+id).click();
    await el('[data-team="2"]').click();
    assert(!(await el('#lens').isVisible()));
    await el('#mines button').nth(10).click();
    assert.match(await el('#mineStatus').innerText(),/510/);
    await shot('.table','terrain');
    assert.match(await el('#bindings').innerText(), /F6/);
    await el('[data-layout="1"]').click();assert.match(await el('#bindings').innerText(),/G \/ M/);
    await el('[data-layout="0"]').click();assert.match(await el('#bindings').innerText(),/A \/ M/);
    const thumbnail = el('.gallery .photo');
    assert.equal(await thumbnail.count(),28);
    await thumbnail.nth(1).click();
    assert.match(await el('#description').innerText(),/接手/);
    await page.keyboard.press('ArrowRight');
    assert.match(await el('#description').innerText(),/六座矿站/);
    await page.keyboard.press('Escape');
    await thumbnail.last().click();await page.keyboard.press('ArrowRight');
    assert.match(await el('#description').innerText(),/主菜单/);await page.keyboard.press('Escape');
    await el('.chapters button').nth(4).click();
    await page.waitForFunction(()=>{const v=document.querySelector('video');return v.currentTime>31.8&&!v.paused;});
    await el('#reel').evaluate(v=>v.pause());
    assert.deepEqual(errors,[]);
    console.log('PASS',health.images,'images, offline playback and controls');
  }finally{await browser.close();}
}
inspect().catch(e=>{console.error(e);process.exitCode=1});
