// Optional independent BLS check. Node 22+, npm install --ignore-scripts --no-save drand-client@1.4.2
import { HttpCachingChain, HttpChainClient, fetchBeacon } from 'drand-client';
import { createHash } from 'node:crypto';
const chainHash = '52db9ba70e0cc0f6eaf7803dd07447a1f5477735fd3f661792ba94600c84e971';
const publicKey = '83cf0f2896adee7eb8b5f01fcad3912212c437e0073e911fb90022d3e760183c8c4b450b6a0a6c3ac6a5776a2d1064510d1fec758c921cc22b0e17e63aaf4bcb5ed66304de9cf809bd274ca73bab4af5a6e9c76a4bc09e76eae8991ef5ece45a';
const round=Number(process.argv[2]), expected=process.argv[3];
if(!Number.isSafeInteger(round)||round<1||!/^[a-f0-9]{64}$/.test(expected))
  throw Error('Usage: node VerifyBeacon.mjs ROUND SHA256_FROM_FAIRCHECK');
const options={disableBeaconVerification:false,noCache:true,chainVerificationParams:{chainHash,publicKey}};
const chain=new HttpCachingChain('https://api.drand.sh/'+chainHash,options);
const beacon=await fetchBeacon(new HttpChainClient(chain,options), round);
if(beacon.round!==round || beacon.randomness!==expected ||
  createHash('sha256').update(Buffer.from(beacon.signature,'hex')).digest('hex')!==expected)
  throw Error('Round or digest mismatch.');
console.log('Verified Quicknet BLS beacon and digest for round', round);
