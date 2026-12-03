// Original stereo dimension-slash SFX, synthesized locally without sampled recordings.
// Run: node Tools/GenerateUltimateAudio.mjs
import fs from 'node:fs';
import path from 'node:path';
import { createHash } from 'node:crypto';
const rate = 44100;
const source = fs.readFileSync('Assets/Scripts/DimensionSlash.cs','utf8');
function cue(name) {
  const match = source.match(new RegExp(`const float ${name} = ([\\d.]+)f`));
  if (!match) throw new Error(`Missing animation cue: ${name}`);
  return Number(match[1]);
}
const first = cue('FirstSlashTime'), spacing = cue('SlashSpacing');
const burst = cue('BurstTime'), impact = cue('DamageTime'), end = cue('SequenceDuration');
const length = Math.ceil((end+.5)*rate);
const left = new Float64Array(length), right = new Float64Array(length);
let seed=94572;
function noise() {
  seed = (Math.imul(seed,1664525)+1013904223) >>> 0;
  return seed/2147483648-1;
}
function add(i,value,pan=0) {
  if(i<0 || i>=length) return;
  left[i] += value*Math.sqrt((1-pan)*.5);
  right[i] += value*Math.sqrt((1+pan)*.5);
}

// An inhaling, rising energy bed leaves room for each sharp directional cut.
let low=0, bass=0, shimmer=0;
for(let i=0;i<Math.floor(burst*rate);i++) {
  const t=i/rate, n=noise();
  low+=.11*(n-low);
  bass+=2*Math.PI*(48+32*t)/rate;
  shimmer+=2*Math.PI*(280+580*t*t)/rate;
  const envelope=Math.min(1,t/.018)*(.18+.55*t)*Math.min(1,(burst-t)/.04);
  const value=envelope*(.13*Math.sin(bass)+.13*low+.055*Math.sin(shimmer)+.04*Math.sin(shimmer*1.503));
  add(i,value,.22*Math.sin(t*9));
}

function slash(at,pan,power,tuning=1) {
  let low=0, body=0, phase=0;
  for(let j=0;j<rate*.19;j++) {
    const q=j/rate,n=noise();
    low+=.4*(n-low); body+=.075*(n-body);
    phase+=2*Math.PI*tuning*(330+2100*Math.exp(-q/.016))/rate;
    const envelope=(1-Math.exp(-q/.0008))*Math.exp(-q/.033);
    let v=(.72*(low-body)+.29*Math.sin(phase))*envelope;
    v+=.075*Math.sin(2*Math.PI*1780*tuning*q)*Math.exp(-q/.064);
    add(Math.round(at*rate)+j,v*power,pan*(1-2*Math.min(q/.13,1)));
  }
}
for(let i=0;i<5;i++) slash(first+i*spacing, i%2===0?-.82:.82, .85, .87+i*.095);
for(let i=0;i<12;i++) slash(burst+i*.0075, i%2===0?-.7:.7, .20, .72+i*.055);

// The bass drop and metallic fracture land precisely on the damage flash.
let boomPhase=0, impactLow=0;
for(let j=0;j<rate*.7;j++) {
  const q=j/rate,n=noise();
  impactLow+=.18*(n-impactLow);
  boomPhase+=2*Math.PI*(47+160*Math.exp(-q/.018))/rate;
  const attack=1-Math.exp(-q/.0007);
  let v=.94*Math.sin(boomPhase)*Math.exp(-q/.15);
  v+=.62*(n-impactLow)*Math.exp(-q/.008)+.65*impactLow*Math.exp(-q/.08);
  v+=.18*Math.sin(2*Math.PI*137*q)*Math.exp(-q/.07);
  v+=.12*Math.sin(2*Math.PI*1160*q)*Math.exp(-q/.16);
  add(Math.round(impact*rate)+j,v*attack,0);
}

// A quiet release signals gameplay resuming; the echo tail can finish naturally.
for(let j=0;j<rate*.21;j++) {
  const q=j/rate;
  const v=.045*Math.sin(2*Math.PI*(680*q-420*q*q))*(1-Math.exp(-q/.003))*Math.exp(-q/.05);
  add(Math.round(end*rate)+j,v,.15);
}
const dryL=left.slice(),dryR=right.slice();
for(const [delay,gain] of [[.047,.16],[.089,.10],[.147,.07],[.219,.045]]) {
  const offset=Math.round(delay*rate);
  for(let i=offset;i<length;i++) {
    left[i]+=dryR[i-offset]*gain;
    right[i]+=dryL[i-offset]*gain;
  }
}
let peak=0;
for(const channel of [left,right]) {
  let previous=0,high=0;
  for(let i=0;i<length;i++) {
    high=.9975*(high+channel[i]-previous); previous=channel[i];
    const fade=Math.max(0,Math.min(1,i/(rate*.001),(length-1-i)/(rate*.06)));
    channel[i]=Math.tanh(high*1.25)*fade;
    peak=Math.max(peak,Math.abs(channel[i]));
  }
}
const wav=Buffer.alloc(44+length*4);
wav.write('RIFF',0); wav.writeUInt32LE(wav.length-8,4); wav.write('WAVEfmt ',8);
wav.writeUInt32LE(16,16); wav.writeUInt16LE(1,20); wav.writeUInt16LE(2,22);
wav.writeUInt32LE(rate,24); wav.writeUInt32LE(rate*4,28); wav.writeUInt16LE(4,32);
wav.writeUInt16LE(16,34); wav.write('data',36); wav.writeUInt32LE(length*4,40);
for(let i=0;i<length;i++) {
  wav.writeInt16LE(Math.round(left[i]/peak*.82*32767),44+i*4);
  wav.writeInt16LE(Math.round(right[i]/peak*.82*32767),46+i*4);
}
const folder=path.resolve('Assets/Resources/Audio/Combat/Ultimate');
const guid=name=>createHash('md5').update('food-survivors-original-sfx/'+name).digest('hex');
fs.mkdirSync(folder,{recursive:true});
if(!fs.existsSync(folder+'.meta')) fs.writeFileSync(folder+'.meta',`fileFormatVersion: 2\nguid: ${guid('Ultimate')}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
const file=path.join(folder,'DimensionSlash_Sequence.wav');
fs.writeFileSync(file,wav);
if(!fs.existsSync(file+'.meta')) fs.writeFileSync(file+'.meta',`fileFormatVersion: 2\nguid: ${guid('Ultimate/DimensionSlash_Sequence.wav')}\nAudioImporter:\n  externalObjects: {}\n  serializedVersion: 7\n  defaultSettings:\n    serializedVersion: 2\n    loadType: 0\n    sampleRateSetting: 0\n    sampleRateOverride: 44100\n    compressionFormat: 0\n    quality: 1\n    conversionMode: 0\n    preloadAudioData: 1\n  platformSettingOverrides: {}\n  forceToMono: 0\n  normalize: 0\n  loadInBackground: 0\n  ambisonic: 0\n  3D: 0\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
fs.mkdirSync('Logs',{recursive:true});
fs.writeFileSync('Logs/DimensionSlashAudioPreview.wav',wav);
console.log(JSON.stringify({file,seconds:length/rate,channels:2,peak:.82,
  singleSlashes:Array.from({length:5},(_,i)=>first+i*spacing),burst,impact,resume:end}));
