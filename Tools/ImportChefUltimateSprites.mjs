// Slices the generated atlas through Unity metadata only; original PNG pixels stay intact.
import fs from 'node:fs';
import { inflateSync } from 'node:zlib';
import { createHash } from 'node:crypto';
const file='Assets/Resources/Art/ChefUltimateSlash.png';
const png=fs.readFileSync(file), width=png.readUInt32BE(16), height=png.readUInt32BE(20);
if(png[24]!==8 || png[25]!==6 || png[28]!==0) throw Error('Expected 8-bit non-interlaced RGBA PNG');
const parts=[];
for(let p=8;p<png.length;) {
  const size=png.readUInt32BE(p), type=png.toString('ascii',p+4,p+8);
  if(type==='IDAT') parts.push(png.subarray(p+8,p+8+size));
  p+=size+12;
}
const raw=inflateSync(Buffer.concat(parts)), stride=width*4, pixels=Buffer.alloc(height*stride);
function paeth(a,b,c) { const p=a+b-c,pa=Math.abs(p-a),pb=Math.abs(p-b),pc=Math.abs(p-c); return pa<=pb&&pa<=pc?a:pb<=pc?b:c; }
for(let y=0;y<height;y++) {
  const filter=raw[y*(stride+1)];
  for(let x=0;x<stride;x++) {
    const at=y*stride+x, a=x>=4?pixels[at-4]:0, b=y?pixels[at-stride]:0,c=y&&x>=4?pixels[at-stride-4]:0;
    const predict=filter===0?0:filter===1?a:filter===2?b:filter===3?Math.floor((a+b)/2):paeth(a,b,c);
    pixels[at]=(raw[y*(stride+1)+1+x]+predict)&255;
  }
}
const alpha=(x,y)=>pixels[(y*width+x)*4+3];
// Locate each connected character instead of including neighbouring blade tips in a grid cell.
const seen=new Uint8Array(width*height), queue=new Int32Array(width*height), components=[];
for(let p=0;p<seen.length;p++) {
  if(seen[p] || pixels[p*4+3]<16) continue;
  let read=0,write=1,minX=width,maxX=0,minY=height,maxY=0; queue[0]=p;seen[p]=1;
  while(read<write) {
    const at=queue[read++],x=at%width,y=Math.floor(at/width);
    minX=Math.min(minX,x);maxX=Math.max(maxX,x);minY=Math.min(minY,y);maxY=Math.max(maxY,y);
    for(let dy=-1;dy<=1;dy++) for(let dx=-1;dx<=1;dx++) {
      const nx=x+dx,ny=y+dy;
      if(nx<0||nx>=width||ny<0||ny>=height) continue;
      const next=ny*width+nx;
      if(!seen[next]&&pixels[next*4+3]>=16) {seen[next]=1;queue[write++]=next;}
    }
  }
  if(write>10000) components.push({minX,maxX,minY,maxY});
}
if(components.length!==8) throw Error(`Expected eight separate characters; found ${components.length}`);
components.sort((a,b)=>Math.floor((a.minY+a.maxY)/height)-Math.floor((b.minY+b.maxY)/height)||a.minX-b.minX);
const frames=[];
for(let index=0;index<components.length;index++) {
  const c=components[index];
  const x=Math.max(0,c.minX-2),right=Math.min(width,c.maxX+3);
  const top=Math.max(0,c.minY-2),bottom=Math.min(height,c.maxY+3);
  let first=bottom,last=top,footMin=right,footMax=x;
  for(let y=top;y<bottom;y++) {
    let count=0;
    for(let px=x;px<right;px++) if(alpha(px,y)>=180) count++;
    if(count>=8) {first=Math.min(first,y);last=Math.max(last,y);}
  }
  if(last<=first) throw Error('Empty sprite cell');
  for(let y=Math.max(first,last-10);y<=last;y++)
    for(let px=x;px<right;px++) if(alpha(px,y)>=180) {footMin=Math.min(footMin,px);footMax=Math.max(footMax,px);}
  frames.push({name:`ChefUltimate_${index}`,id:21300000+index*2,
    x,y:height-bottom,width:right-x,height:bottom-top,visibleHeight:last-first+1,
    pivotX:((footMin+footMax)/2-x)/(right-x),pivotY:(bottom-1-last)/(bottom-top)});
}
const guid=name=>createHash('md5').update('food-survivors-chef-ultimate/'+name).digest('hex');
const ppu=((frames[0].visibleHeight+frames[7].visibleHeight)/2/1.05).toFixed(4);
let meta=fs.readFileSync('Assets/Art/ChefStanding.png.meta','utf8').replaceAll('\r\n','\n');
meta=meta.replace(/^guid:.*$/m,`guid: ${guid('atlas-v1')}`)
 .replace('  internalIDToNameTable: []','  internalIDToNameTable:\n'+frames.map(f=>`  - first:\n      213: ${f.id}\n    second: ${f.name}`).join('\n'))
 .replace('  spriteMode: 1','  spriteMode: 2')
 .replace(/  spritePixelsToUnits: .*/,`  spritePixelsToUnits: ${ppu}`)
 .replace(/maxTextureSize: 2048/g,'maxTextureSize: 4096')
 .replace('  spriteGenerateFallbackPhysicsShape: 1','  spriteGenerateFallbackPhysicsShape: 0')
 .replace(/  userData: .*/,'  userData: chef-ultimate-atlas-v1');
const entries=frames.map(f=>`    - serializedVersion: 2\n      name: ${f.name}\n      rect:\n        serializedVersion: 2\n        x: ${f.x}\n        y: ${f.y}\n        width: ${f.width}\n        height: ${f.height}\n      alignment: 9\n      pivot: {x: ${f.pivotX.toFixed(6)}, y: ${f.pivotY.toFixed(6)}}\n      border: {x: 0, y: 0, z: 0, w: 0}\n      customData: \n      outline: []\n      physicsShape: []\n      tessellationDetail: -1\n      bones: []\n      spriteID: ${guid(f.name)}\n      internalID: ${f.id}\n      vertices: []\n      indices: \n      edges: []\n      weights: []`).join('\n');
const sheet=`  spriteSheet:\n    serializedVersion: 2\n    sprites:\n${entries}\n    outline: []\n    customData: \n    physicsShape: []\n    bones: []\n    spriteID: ${guid('sheet')}\n    internalID: 0\n    vertices: []\n    indices: \n    edges: []\n    weights: []\n    secondaryTextures: []\n    spriteCustomMetadata:\n      entries: []\n    nameFileIdTable:\n${frames.map(f=>`      ${f.name}: ${f.id}`).join('\n')}\n`;
meta=meta.replace(/  spriteSheet:[\s\S]*?(?=  mipmapLimitGroupName:)/,sheet);
fs.writeFileSync(file+'.meta',meta);
fs.writeFileSync('Logs/ChefUltimateSpriteLayout.json',JSON.stringify({width,height,ppu:Number(ppu),guid:guid('atlas-v1'),frames},null,2));
console.log(JSON.stringify({width,height,ppu:Number(ppu),guid:guid('atlas-v1'),frames:frames.length,
  transparentPixels:Array.from({length:width*height},(_,i)=>pixels[i*4+3]===0?1:0).reduce((s,x)=>s+x,0)}));
