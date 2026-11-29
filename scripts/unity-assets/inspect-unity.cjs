const fs = require('fs');
const path = require('path');
function open(file) {
  const b=fs.readFileSync(file); let p=20;
  const u=()=>{const x=b.readUInt32LE(p);p+=4;return x;};
  const i=()=>{const x=b.readInt32LE(p);p+=4;return x;};
  const s=()=>{const x=b.readInt16LE(p);p+=2;return x;};
  const c=()=>{const x=b[p];p++;return x;};
  const z=()=>{const e=b.indexOf(0,p);const x=b.toString('utf8',p,e);p=e+1;return x;};
  const version=z(), platform=i(), trees=c(), count=i(), types=[];
  for(let n=0;n<count;n++) {const id=i(),stripped=c(),script=s();if(id===114)p+=16;p+=16;if(trees){const nodes=i(),strings=i();p+=nodes*24+strings;}types.push({id,script});}
  const data=b.readUInt32BE(12), objects=[], objectCount=i();
  for(let n=0;n<objectCount;n++){p=(p+3)&~3;const id=Number(b.readBigInt64LE(p));p+=8;const offset=u(),size=u(),type=i();objects.push({id,offset:data+offset,size,type:types[type].id,script:types[type].script});}
  const scriptCount=i();p+=scriptCount*12;
  const externalCount=i(), external=[];
  for(let n=0;n<externalCount;n++){z();p+=16;i();external.push(z());}
  return {file,b,version,types,objects,external};
}
function str(b,p){const len=b.readInt32LE(p);if(len<0||len>10000)throw new Error('Bad string '+len+' at '+p);return b.toString('utf8',p+4,p+4+len);}
function ptr(b,p){return {file:b.readInt32LE(p),id:Number(b.readBigInt64LE(p+4))};}
function gameObject(a,o){let p=o.offset,n=a.b.readInt32LE(p);p+=4;const components=[];for(let k=0;k<n;k++){components.push(ptr(a.b,p));p+=12;}p+=4;const name=str(a.b,p);return {id:o.id,name,components};}
function transform(a,o){let p=o.offset+52;const n=a.b.readInt32LE(p);p+=4;const children=[];for(let i=0;i<n;i++){children.push(ptr(a.b,p));p+=12;}const parent=ptr(a.b,p);p+=12;const pair=()=>{const v=[a.b.readFloatLE(p),a.b.readFloatLE(p+4)];p+=8;return v;};return {go:ptr(a.b,o.offset).id,children,parent,min:pair(),max:pair(),pos:pair(),size:pair(),pivot:pair()};}
module.exports={open,str,ptr,gameObject,transform};
if(require.main===module){for(const file of process.argv.slice(2)){const a=open(file);console.log(JSON.stringify({file:path.basename(file),version:a.version,types:a.types,objects:a.objects.length,external:a.external}));for(const o of a.objects.filter(o=>o.type===1)){try{const go=gameObject(a,o);if(/desk|hidden|drawer|workbench/i.test(go.name))console.log(JSON.stringify(go));}catch(e){console.log('GameObject parse failed: '+e.message);break;}}}}
