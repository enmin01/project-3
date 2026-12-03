// Original synthesized game SFX. No recordings or third-party audio are used.
// Run with: node Tools/GenerateCombatAudio.mjs
import fs from 'node:fs';
import path from 'node:path';
import { createHash } from 'node:crypto';
const rate = 44100;
const root = path.resolve('Assets/Resources/Audio/Combat');
const guid = name => createHash('md5').update('food-survivors-original-sfx/' + name).digest('hex');
function random(seed) {
  return () => { seed |= 0; seed = seed + 0x6d2b79f5 | 0;
    let v = Math.imul(seed ^ seed >>> 15, 1 | seed);
    v = v + Math.imul(v ^ v >>> 7, 61 | v) ^ v;
    return ((v ^ v >>> 14) >>> 0) / 4294967296;
  };
}
function folder(p) {
  if (!fs.existsSync(p)) {
    fs.mkdirSync(p, { recursive: true });
    fs.writeFileSync(p + '.meta', `fileFormatVersion: 2\nguid: ${guid(path.relative(root,p))}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
  }
}
for (const p of ['Assets/Resources','Assets/Resources/Audio',root,...['Pepper','Splat','Shotgun'].map(n=>path.join(root,n))]) folder(p);
function finish(data) {
  // Remove DC and apply short, smooth attack/release ramps to prevent clicks.
  let prev = 0, high = 0;
  for (let i=0;i<data.length;i++) {
    high = .997 * (high + data[i] - prev); prev = data[i];
    const fade = Math.min(1,i/(rate*.0008),(data.length-1-i)/(rate*.018));
    data[i] = Math.tanh(high * 1.4) * Math.max(0,fade);
  }
  let peak = Math.max(...data.map(Math.abs));
  for(let i=0;i<data.length;i++) data[i] *= .78 / peak;
  return data;
}
function gun(seed, heavy=false) {
  const rng=random(seed), length=heavy?.31:.135, out=new Float64Array(Math.ceil(rate*length));
  let low=0, phase=0;
  const tuning=.94+rng()*.12;
  for(let i=0;i<out.length;i++) {
    const t=i/rate, n=rng()*2-1;
    low += .32*(n-low);
    phase += 2*Math.PI*(heavy?65:115)*tuning/rate + 2*Math.PI*420*Math.exp(-t/.006)/rate;
    let v=.68*Math.sin(phase)*Math.exp(-t/(heavy?.06:.024));
    v += .55*(n-low)*Math.exp(-t/.009) + (heavy?.85:.42)*low*Math.exp(-t/(heavy?.055:.026));
    v += .12*Math.sin(2*Math.PI*1360*t*tuning)*Math.exp(-t/.012);
    for(const start of (heavy?[.105,.178]:[.04,.082])) {
      const q=t-start;
      if(q>=0) v += .13*(n+.5*Math.sin(2*Math.PI*930*q))*Math.exp(-q/.005);
    }
    out[i]=v;
  }
  return finish(out);
}
function splat(seed) {
  const rng=random(seed), out=new Float64Array(Math.ceil(rate*.255));
  const drops=Array.from({length:7},(_,i)=>({start:.008+i*.021+rng()*.01,f:420+rng()*1350,phase:0}));
  let low=0, body=0, bassPhase=0;
  for(let i=0;i<out.length;i++) {
    const t=i/rate,n=rng()*2-1;
    low+=.24*(n-low); body+=.045*(n-body);
    bassPhase+=2*Math.PI*(70+170*Math.exp(-t/.018))/rate;
    let v=.52*(low-body)*Math.exp(-t/.061)*(1+.6*Math.sin(2*Math.PI*78*t));
    v += .19*(n-low)*Math.exp(-t/.005)+.42*Math.sin(bassPhase)*Math.exp(-t/.04);
    for(const d of drops) {
      const q=t-d.start;
      if(q>=0) {
        d.phase+=2*Math.PI*(105+d.f*Math.exp(-q/.009))/rate;
        v += .16*Math.sin(d.phase)*Math.exp(-q/.015)*(1-Math.exp(-q/.0008));
      }
    }
    out[i]=v;
  }
  return finish(out);
}
function wav(file,data) {
  const b=Buffer.alloc(44+data.length*2);
  b.write('RIFF',0); b.writeUInt32LE(b.length-8,4); b.write('WAVEfmt ',8);
  b.writeUInt32LE(16,16); b.writeUInt16LE(1,20); b.writeUInt16LE(1,22);
  b.writeUInt32LE(rate,24); b.writeUInt32LE(rate*2,28); b.writeUInt16LE(2,32);
  b.writeUInt16LE(16,34); b.write('data',36); b.writeUInt32LE(data.length*2,40);
  for(let i=0;i<data.length;i++) b.writeInt16LE(Math.round(Math.max(-1,Math.min(1,data[i]))*32767),44+i*2);
  fs.writeFileSync(file,b);
}
const clips={};
for(const [kind,count] of [['Pepper',3],['Splat',3],['Shotgun',2]]) {
  for(let i=0;i<count;i++) {
    const relative=`${kind}/${kind}_${i+1}.wav`, file=path.join(root,relative);
    const samples=kind==='Splat'?splat(811+i*37):gun(191+i*29,kind==='Shotgun');
    clips[relative]=samples;
    wav(file,samples);
    if(!fs.existsSync(file+'.meta')) fs.writeFileSync(file+'.meta',`fileFormatVersion: 2\nguid: ${guid(relative)}\nAudioImporter:\n  externalObjects: {}\n  serializedVersion: 7\n  defaultSettings:\n    serializedVersion: 2\n    loadType: 0\n    sampleRateSetting: 0\n    sampleRateOverride: 44100\n    compressionFormat: 0\n    quality: 1\n    conversionMode: 0\n    preloadAudioData: 1\n  platformSettingOverrides: {}\n  forceToMono: 1\n  normalize: 0\n  loadInBackground: 0\n  ambisonic: 0\n  3D: 0\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
    const rms=Math.sqrt(samples.reduce((s,x)=>s+x*x,0)/samples.length);
    console.log(`${relative}: ${(samples.length/rate).toFixed(3)}s, peak 0.780, RMS ${rms.toFixed(3)}`);
  }
}
const preview=new Float64Array(rate*4);
function mix(clip,time,gain) {
  const offset=Math.round(time*rate);
  for(let i=0;i<clip.length&&offset+i<preview.length;i++) preview[offset+i]+=clip[i]*gain;
}
mix(clips['Pepper/Pepper_1.wav'],.2,.55);
mix(clips['Splat/Splat_1.wav'],.4,.55);
for(let i=0;i<10;i++) {
  mix(clips[`Pepper/Pepper_${i%3+1}.wav`],1+i/12,.42);
  mix(clips[`Splat/Splat_${i%3+1}.wav`],1.11+i/12,.36);
}
mix(clips['Shotgun/Shotgun_1.wav'],2.65,.7);
mix(clips['Splat/Splat_2.wav'],2.69,.55);
wav(path.resolve('Logs/CombatAudioPreview.wav'),preview);
