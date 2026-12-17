// Pass EDGE_PATH or use the standard Windows Edge installation. Requires Playwright.
const {chromium}=require("playwright"),assert=require("node:assert/strict"),path=require('node:path'),fs=require('node:fs'),url=require('node:url');
(async()=>{
 fs.mkdirSync("output/pdf",{recursive:true});fs.mkdirSync("tmp/pdfs",{recursive:true});
 const browser=await chromium.launch({executablePath:process.env.EDGE_PATH||'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe',headless:true});
 try {
 const page=await browser.newPage({viewport:{width:1250,height:840}}),errors=[];
 page.on('pageerror',e=>errors.push(e.message));page.on('requestfailed',q=>{if(!q.url().endsWith('.wav'))errors.push(q.url())});
 await page.goto(url.pathToFileURL(path.resolve('index.html')).href);
 await page.evaluate(()=>document.fonts.ready);
 assert.equal(await page.locator('#gallery button').count(),6);
 assert(await page.evaluate(()=>Array.from(document.images).every(i=>i.naturalWidth>0)));
 await page.emulateMedia({media:'print'});
 console.log(await page.evaluate(()=>Array.from(document.querySelectorAll('section')).map(e=>[e.id,e.scrollHeight,e.offsetHeight,e.scrollWidth])));
 await page.pdf({path:'output/pdf/下班了捞人-开发与美术提案.pdf',printBackground:true,preferCSSPageSize:true,tagged:true});
 await page.emulateMedia({media:'screen'});
 const card=page.locator('#gallery button').first(),modal=page.locator('dialog');
 await card.click();await modal.waitFor();await page.waitForTimeout(100);
 await page.screenshot({path:'tmp/pdfs/view.png'});
 let b=await modal.locator('canvas').boundingBox();
 const before=await modal.locator('canvas').evaluate(c=>c.toDataURL().slice(-8000));
 await page.mouse.move(b.x+210,b.y+120);await page.mouse.down();await page.mouse.move(b.x+444,b.y+260,{steps:10});await page.mouse.up();await page.waitForTimeout(80);
 assert.notEqual(before,await modal.locator('canvas').evaluate(c=>c.toDataURL().slice(-8000)));
 for(let j=0;j<6;j++){await page.click('#next');await page.waitForTimeout(40);assert(await modal.locator('canvas').evaluate(c=>c.getContext('2d').getImageData(0,0,c.width,c.height).data.some(x=>x>0)))}
 await page.click('#prev');await page.click('#reset');await page.keyboard.press("Escape");assert(!(await modal.isVisible()));
 for(const el of await page.locator('[data-sfx]').all()){
   await el.click();await page.waitForFunction(()=>audio&&audio.currentTime>0,{},{timeout:2500});
   await page.waitForFunction(()=>!audio,{},{timeout:4000});
 }
 for(const width of [1440,820,740,390,320]){
   await page.setViewportSize({width,height:830});await page.waitForTimeout(100);
   const full=await page.evaluate(()=>document.documentElement.scrollWidth);console.log('viewport',width,full);assert(full<=width+1);
   if(width===390){await page.evaluate(()=>window.scrollTo(0,0));await page.screenshot({path:'tmp/pdfs/phone.png'});await card.click();await page.waitForTimeout(100);await page.screenshot({path:'tmp/pdfs/mobileprop.png'});await page.click('#close')}
 }
 assert.deepEqual(errors,[]);console.log('Preview passed');
 }finally{await browser.close()}
})().catch(err=>{console.error(err);process.exitCode=1})
