// Orthographic offline preview. Software depth buffer keeps surfaces ordered without WebGL.
function drawProp(canvas,model,yaw,pitch){
  const n=canvas.width, h=canvas.height,ctx=canvas.getContext('2d');
  const buf=ctx.createImageData(n,h),dep=new Float32Array(n*h).fill(-1e6);
  const a=Math.sin(yaw),b=Math.cos(yaw),s=Math.sin(pitch),c=Math.cos(pitch);
  const middle=[0,1,2].map(i=>{let v=model.v.map(p=>p[i]);return (Math.max(...v)+Math.min(...v))/2});
  const k=Math.min(n,h)*.915/Math.max(model.size[1]*1.17,Math.hypot(model.size[0],model.size[2]),Math.hypot(...model.size)*.84);
  const coords=model.v.map(v=>{
    let [x,y,z]=v.map((q,i)=>(q-middle[i])*k);
    const d=z*b+x*a;
    return [n*.5+b*x-a*z,h*.5-y*c+d*s,d*c+y*s];
  });
  const col={};for(const [name,rgb] of Object.entries(shades))col[name]=rgb.match(/../g).map(v=>parseInt(v,16));
  for (const [mat,i,j,t] of model.f){
    const [x,y,z]=coords[i],[r,u,q]=coords[j],[l,o,w]=coords[t];
    const ax=r-x,ay=u-y,az=q-z,bx=l-x,by=o-y,bz=w-z;
    let nz=ax*by-ay*bx;if(nz>=-1e-6)continue;
    const nx=ay*bz-az*by,ny=az*bx-ax*bz;
    const len=Math.hypot(nx,ny,nz);
    const diffuse=(nx*.42+ny*.78-nz*.46)/len;
    const light=.71+.38*diffuse+.055*(1+nz/len);
    const [R,G,B]=col[mat].map(v=>v*light+7);
    const left=Math.max(0,Math.floor(Math.min(x,r,l))),right=Math.min(n-1,Math.ceil(Math.max(x,r,l)));
    const low=Math.max(0,Math.floor(Math.min(y,u,o))),high=Math.min(h-1,Math.ceil(Math.max(y,u,o)));
    for(let py=low;py<=high;py++)for(let px=left;px<=right;px++){
      const dx=px-x,dy=py-y,U=(dx*by-dy*bx)/nz,V=(ax*dy-ay*dx)/nz;
      if(U<-.00001||V<-.00001||U+V>1.00001)continue;
      let d=z+az*U+bz*V,at=py*n+px;
      if(d<dep[at])continue;
      dep[at]=d;
      const offset=at*4;buf.data[offset]=R;buf.data[offset+1]=G;buf.data[offset+2]=B;buf.data[offset+3]=255;
    }
  }
  ctx.putImageData(buf,0,0);
}
const gallery=document.querySelector('#gallery');
const buttons=models.map((model,i)=>{
 const b=document.createElement('button');b.className='object';b.innerHTML='<canvas width="540" height="358" aria-hidden="true"></canvas><span>'+model.name+'</span><small>'+model.id+'　·　'+model.f.length+' 面</small>';
 const c=b.querySelector('canvas'),pitch=i===2?.86:.33;
 gallery.appendChild(b);drawProp(c,model,i===5?-.28:.66,pitch);b.onclick=()=>openProp(i);return b;
});
const modal=document.querySelector('dialog'),view=modal.querySelector('canvas');
let selected=0,yaw=0,pitch=0,grab=null,raf=0;
function refresh(){cancelAnimationFrame(raf);raf=requestAnimationFrame(()=>drawProp(view,models[selected],yaw,pitch))}
function resetPose(){yaw=selected===5?-.28:.66;pitch=selected===2?.86:.33;refresh()}
function openProp(i){
 selected=(i+models.length)%models.length;const d=models[selected];
 modal.querySelector('h2').textContent=d.name;
 modal.querySelector('#spec').textContent=d.size.map(x=>x.toFixed(3)).join(' × ')+' 米　·　'+d.f.length+' 三角面';
 modal.querySelector('#obj').href='kit/models/'+d.id+'.obj';
 modal.querySelector('#mtl').href='kit/models/'+d.id+'.mtl';
 if(!modal.open)modal.showModal();resetPose();
}
view.onpointerdown=e=>{view.setPointerCapture(e.pointerId);grab=[e.clientX,e.clientY,yaw,pitch]};
view.onpointermove=e=>{if(!grab)return;yaw=grab[2]-(e.clientX-grab[0])*.012;pitch=Math.max(-1.3,Math.min(1.48,grab[3]+(e.clientY-grab[1])*.01));refresh()};
view.onlostpointercapture=()=>grab=null;
modal.onkeydown=e=>{if(e.key==='ArrowLeft'||e.key==='ArrowRight'){yaw+=e.key==='ArrowLeft'?.25:-.25;refresh();e.preventDefault()}};
modal.onclick=e=>{if(e.target===modal)modal.close()};
document.querySelector('#close').onclick=()=>modal.close();
document.querySelector('#prev').onclick=()=>openProp(selected-1);
document.querySelector('#next').onclick=()=>openProp(selected+1);
document.querySelector('#reset').onclick=resetPose;
let audio;
for (const el of document.querySelectorAll('[data-sfx]')){
 el.onclick=async()=>{
   const last=audio;
   if(last){last.pause();last.btn.classList.remove('hearing');audio=null;if(last.btn===el)return}
   const clip=new Audio('kit/sfx/SFX_'+el.dataset.sfx+'.wav');audio=clip;
   clip.btn=el;clip.volume=.42;el.classList.add('hearing');
   clip.onended=()=>{el.classList.remove('hearing');if(clip===audio)audio=null};
   try{await clip.play()}catch(e){if(e.name!=='AbortError'){clip.onended();el.title='请检查 kit/sfx 目录';}}
 };
}
function fit(){document.querySelector('main').style.zoom=window.innerWidth>740?Math.min(1,(window.innerWidth-32)/1200):1}
window.onresize=fit;fit()
