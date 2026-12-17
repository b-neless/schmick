// Render isolated copies of the game on the CI host. Never use a personal browser profile.
const { chromium }=require('playwright-core')
const path=require('node:path'),fs=require('node:fs'),{pathToFileURL}=require('node:url')
async function main(){
 let browser=await chromium.launch({channel:'chrome',headless:true,args:['--mute-audio']})
 try{
 let page=await browser.newPage({viewport:{width:1152,height:648}})
 let errors=[]
 page.on('pageerror',e=>{errors.push(e.message);console.error(e.stack)})
 page.on('console',m=>{if(m.type()==='error')console.error(m.text().slice(0,140))})
 let src=fs.existsSync('dist/KingSchmick.html')?'dist/KingSchmick.html':'game/index.html'
 await page.goto(pathToFileURL(path.resolve(src)).href)
 await page.locator('.play').waitFor({timeout:30000})
 await page.evaluate(()=>{window.requestAnimationFrame=()=>0})
 async function shot(label){
  await page.waitForTimeout(670)
  let buf=await page.screenshot({type:'jpeg',quality:80})
  fs.mkdirSync('previews',{recursive:true});fs.writeFileSync('previews/'+label+'.jpg',buf)
  if(process.env.GITHUB_REF==='refs/heads/playtest'){
   let data=buf.toString('base64')
   for(let i=0;i<data.length;i+=8000)console.log('FRAME '+label+' '+data.slice(i,i+8000))
  }
 }
 await shot('hub')
 for(let screen of ['equipment','shop','quests','atlas','book','help','loadout']){
  let check=await page.evaluate(a=>{change('menu');perform(a);let el=document.querySelector('.panel');return [state,el.scrollHeight,el.clientHeight]},screen)
  console.log('layout',check)
  if(screen==='shop')await shot('shop')
 }
 await page.evaluate(()=>{change('menu');bank().coins=300;perform('shop');perform('buy0');perform('buy0');perform('buy1');perform('equipment');perform('wear1');if(bank().wear[0]!==1||bank().items[0]!==2||bank().coins!==195)throw Error('gear purchase failed');change('menu')})
 await page.locator('.play').click()
 await page.evaluate(()=>{if(state!=='run'||p.forge.focus!==0||p.forge.reach!==6)throw Error('gear not equipped');keys.KeyJ=true;for(let j=0;j<72;j++){T+=1/60;step(1/60)}drawPlay()})
 await shot('run')
 await page.evaluate(()=>{skills=[{id:25,rank:4,rune:1,cd:.3,count:0},{id:0,rank:1,rune:5,cd:1,count:0}];draft();drawPlay()})
 await shot('cards')
 await page.locator('.card').first().click()
 await page.evaluate(()=>{if(state!=='run')throw Error('card selection');start();skills=[25,26,1,3,6].map((id,i)=>({id,rune:1,rank:3,count:0,cd:i*.07}));for(let j=0;j<45;j++){T+=1/60;step(1/60)}drawPlay()})
 await shot('attack')
 await page.evaluate(()=>{
  for(let id=0;id<schools.length;id++){
   for(let rank=1;rank<=5;rank++){
    start();p.inv=100;keys={};skills=[{id,rank,count:0,rune:(id+rank)%20,cd:0}]
    for(let j=0;j<140;j++){step(1/60);T+=1/60;if(state==='cards')choose(0);if(rank===5&&j%11===0)drawPlay()}
    if(!Number.isFinite(p.hp+p.x+clock+kills))throw Error('invalid skill '+id)
   }
  }
  for(let i=0;i<5;i++){start();road.down=i;beginDistrict();raiseBoss();drawPlay();victoryLoot();choose(0);resumeCamp();if(road.down!==i+1)throw Error('Checkpoint');drawPlay()}
  change('pause');perform('resume');if(state!=='run')throw Error('Resume')
 })
 if(errors.length)throw Error(errors.join(', '))
 console.log('PASS hub, gear, cards, all 140 skill ranks, five boss checkpoints and pause')
 }finally{await browser.close()}
}
main().catch(e=>{console.error(e);process.exitCode=1})

