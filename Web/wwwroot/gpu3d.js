import * as THREE from 'three';
import { EffectComposer } from './vendor/three/postprocessing/EffectComposer.js';
import { RenderPass } from './vendor/three/postprocessing/RenderPass.js';
import { UnrealBloomPass } from './vendor/three/postprocessing/UnrealBloomPass.js';
import { OutputPass } from './vendor/three/postprocessing/OutputPass.js';

// C# SoundKind 열거형 인덱스 (Arena.cs와 1:1 일치)
const SK = {
  Step: 0, Metal: 1, Shot: 2, Impact: 3, Slash: 4, Hit: 5, Burst: 6, DrawBlade: 8,
  Dash: 11, Parry: 12, FireCast: 18, FireImpact: 19, Lift: 20, Land: 21,
  Shield: 22, Shatter: 23, Counter: 24, WindReturn: 26, BoltClash: 27,
  Airburst: 29, Jump: 30, WallKick: 31, AirCut: 32, FireJet: 33, Shockwave: 37,
  FlameSlash: 42, BossPulse: 46, PerfectDodge: 47,
  EchoPulse: 48, GaleSlash: 49, UltActivate: 50, MeteorSlam: 51
};

// 프로시저럴 고해상도 512x512 PBR 텍스처 생성기 (외부 이미지 파일 0개, 100% 즉석 베이킹)
function makePbrTextures() {
  const makeCanvas = (size, draw) => {
    const cv = document.createElement('canvas');
    cv.width = cv.height = size;
    const g = cv.getContext('2d');
    draw(g, size);
    const tex = new THREE.CanvasTexture(cv);
    tex.wrapS = tex.wrapT = THREE.RepeatWrapping;
    tex.anisotropy = 4;
    return tex;
  };

  // 1) 고대 현무암 석판 (알베도 + 범프)
  const stoneColor = makeCanvas(512, (g, s) => {
    g.fillStyle = '#6c767c';
    g.fillRect(0, 0, s, s);
    for (let i = 0; i < 4200; i++) {
      const x = Math.random() * s, y = Math.random() * s;
      const v = 88 + Math.floor(Math.random() * 48);
      g.fillStyle = `rgb(${v},${v + 5},${v + 9})`;
      g.fillRect(x, y, 2 + Math.random() * 6, 2 + Math.random() * 6);
    }
    g.strokeStyle = 'rgba(22,28,32,0.72)';
    g.lineWidth = 4;
    for (let r = 0; r < 4; r++) {
      const y = r * (s / 4);
      g.beginPath(); g.moveTo(0, y); g.lineTo(s, y); g.stroke();
      const off = (r % 2) * (s / 8);
      for (let c = 0; c < 4; c++) {
        const x = (c * (s / 4) + off) % s;
        g.beginPath(); g.moveTo(x, y); g.lineTo(x, y + s / 4); g.stroke();
      }
    }
    // 은은한 금빛 음각 미세 하이라이트
    g.strokeStyle = 'rgba(218,184,118,0.16)';
    g.lineWidth = 1.5;
    g.strokeRect(12, 12, s - 24, s - 24);
  });
  stoneColor.colorSpace = THREE.SRGBColorSpace;

  const stoneBump = makeCanvas(512, (g, s) => {
    g.fillStyle = '#909090';
    g.fillRect(0, 0, s, s);
    for (let i = 0; i < 3600; i++) {
      const v = 105 + Math.floor(Math.random() * 75);
      g.fillStyle = `rgb(${v},${v},${v})`;
      g.fillRect(Math.random() * s, Math.random() * s, 3 + Math.random() * 5, 3 + Math.random() * 5);
    }
    g.strokeStyle = '#202020';
    g.lineWidth = 5;
    for (let r = 0; r < 4; r++) {
      const y = r * (s / 4);
      g.beginPath(); g.moveTo(0, y); g.lineTo(s, y); g.stroke();
      const off = (r % 2) * (s / 8);
      for (let c = 0; c < 4; c++) {
        const x = (c * (s / 4) + off) % s;
        g.beginPath(); g.moveTo(x, y); g.lineTo(x, y + s / 4); g.stroke();
      }
    }
  });

  // 2) 사이버-동양 성소 메탈 패널 (시험실 바닥·벽·기둥)
  const metalColor = makeCanvas(512, (g, s) => {
    g.fillStyle = '#334247';
    g.fillRect(0, 0, s, s);
    for (let y = 0; y < s; y += 2) {
      const v = 46 + Math.floor(Math.random() * 14);
      g.fillStyle = `rgb(${v},${v + 12},${v + 15})`;
      g.fillRect(0, y, s, 1);
    }
    g.strokeStyle = '#182226';
    g.lineWidth = 4;
    for (let k = 0; k < 4; k++) {
      g.strokeRect(k * 128 + 3, 3, 122, 122);
      g.strokeRect(k * 128 + 3, 131, 122, 122);
      g.strokeRect(k * 128 + 3, 259, 122, 122);
      g.strokeRect(k * 128 + 3, 387, 122, 122);
    }
    g.strokeStyle = 'rgba(115,215,198,0.22)';
    g.lineWidth = 2;
    g.beginPath(); g.moveTo(0, 256); g.lineTo(s, 256); g.moveTo(256, 0); g.lineTo(256, s); g.stroke();
  });
  metalColor.colorSpace = THREE.SRGBColorSpace;

  const metalBump = makeCanvas(512, (g, s) => {
    g.fillStyle = '#a0a0a0';
    g.fillRect(0, 0, s, s);
    g.strokeStyle = '#1a1a1a';
    g.lineWidth = 5;
    for (let r = 0; r < 4; r++) {
      for (let c = 0; c < 4; c++) {
        g.strokeRect(c * 128 + 3, r * 128 + 3, 122, 122);
      }
    }
  });

  // 3) 단청 붉은 목재 텍스처
  const woodColor = makeCanvas(256, (g, s) => {
    g.fillStyle = '#6c342b';
    g.fillRect(0, 0, s, s);
    for (let x = 0; x < s; x += 2) {
      const d = Math.floor(Math.sin(x * 0.19) * 10 + Math.random() * 14);
      g.fillStyle = `rgb(${102 + d},${48 + Math.floor(d * 0.5)},${40 + Math.floor(d * 0.4)})`;
      g.fillRect(x, 0, 2, s);
    }
    g.fillStyle = 'rgba(220,175,98,0.28)';
    g.fillRect(0, 20, s, 8);
    g.fillRect(0, s - 28, s, 8);
  });
  woodColor.colorSpace = THREE.SRGBColorSpace;

  // 4) 노을 스카이돔 텍스처
  const skySunset = makeCanvas(512, (g, s) => {
    const grd = g.createLinearGradient(0, 0, 0, s);
    grd.addColorStop(0.00, '#11162b');
    grd.addColorStop(0.28, '#2b2442');
    grd.addColorStop(0.46, '#7a3b48');
    grd.addColorStop(0.55, '#db6a46');
    grd.addColorStop(0.62, '#f7b267');
    grd.addColorStop(0.70, '#5a3a45');
    grd.addColorStop(1.00, '#141822');
    g.fillStyle = grd;
    g.fillRect(0, 0, s, s);
    // 은은한 노을 구름 띠
    for (let i = 0; i < 48; i++) {
      const y = s * (0.34 + Math.random() * 0.25);
      const x = Math.random() * s;
      const w = 45 + Math.random() * 120;
      const h = 4 + Math.random() * 12;
      g.fillStyle = `rgba(255, ${155 + Math.floor(Math.random() * 75)}, 110, ${0.08 + Math.random() * 0.14})`;
      g.beginPath();
      g.ellipse(x, y, w, h, 0, 0, Math.PI * 2);
      g.fill();
    }
    // 황금빛 석양 태양
    const sunGrd = g.createRadialGradient(s * 0.34, s * 0.56, 4, s * 0.34, s * 0.56, 68);
    sunGrd.addColorStop(0, 'rgba(255,250,220,1)');
    sunGrd.addColorStop(0.25, 'rgba(255,204,120,0.85)');
    sunGrd.addColorStop(1, 'rgba(255,120,60,0)');
    g.fillStyle = sunGrd;
    g.beginPath();
    g.arc(s * 0.34, s * 0.56, 68, 0, Math.PI * 2);
    g.fill();
  });
  skySunset.colorSpace = THREE.SRGBColorSpace;
  skySunset.wrapS = THREE.RepeatWrapping;
  skySunset.wrapT = THREE.ClampToEdgeWrapping;

  return { stoneColor, stoneBump, metalColor, metalBump, woodColor, skySunset };
}

// 초승달 3D 검기 슬래시 아크 지오메트리 생성
function createSlashGeometry(innerR, outerR, spanRad, segs = 22) {
  const geo = new THREE.BufferGeometry();
  const pos = [];
  const uvs = [];
  const idx = [];
  for (let i = 0; i <= segs; i++) {
    const t = i / segs;
    const a = -spanRad * 0.5 + spanRad * t;
    const taper = Math.sin(t * Math.PI);
    const rIn = outerR - (outerR - innerR) * (0.18 + 0.82 * taper);
    const ca = Math.cos(a), sa = Math.sin(a);
    pos.push(ca * rIn, 0, sa * rIn);
    pos.push(ca * outerR, 0, sa * outerR);
    uvs.push(t, 0, t, 1);
    if (i < segs) {
      const k = i * 2;
      idx.push(k, k + 1, k + 2, k + 1, k + 3, k + 2);
    }
  }
  geo.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
  geo.setAttribute('uv', new THREE.Float32BufferAttribute(uvs, 2));
  geo.setIndex(idx);
  geo.computeVertexNormals();
  return geo;
}

// 고디테일 곡선 장검 모델 (캐릭터 및 1인칭 뷰모델 공용, 4종 테마 PBR 금속 + 발광 칼날)
function createKatanaModel(scale = 1.0) {
  const root = new THREE.Group();

  const hiltMat = new THREE.MeshStandardMaterial({ color: 0x2c2528, roughness: 0.72, metalness: 0.25 });
  const wrapMat = new THREE.MeshStandardMaterial({ color: 0xd9b36c, roughness: 0.38, metalness: 0.78 });
  const guardMat = new THREE.MeshStandardMaterial({ color: 0xe6be73, roughness: 0.28, metalness: 0.88, emissive: 0x33200a, emissiveIntensity: 0.2 });
  const bladeMat = new THREE.MeshStandardMaterial({ color: 0xdde8ec, roughness: 0.18, metalness: 0.94, emissive: 0x000000, emissiveIntensity: 0.0 });
  const edgeMat = new THREE.MeshStandardMaterial({ color: 0xfff8e6, roughness: 0.12, metalness: 0.85, emissive: 0xff9248, emissiveIntensity: 0.25 });

  // 손잡이 (자루 + 금사 매듭 + 폼멜)
  const hilt = new THREE.Mesh(new THREE.CylinderGeometry(0.017 * scale, 0.020 * scale, 0.24 * scale, 10), hiltMat);
  hilt.position.y = -0.06 * scale;
  root.add(hilt);
  for (let i = 0; i < 6; i++) {
    const band = new THREE.Mesh(new THREE.TorusGeometry(0.019 * scale, 0.004 * scale, 6, 12), wrapMat);
    band.rotation.x = Math.PI * 0.5;
    band.position.y = (-0.15 + i * 0.036) * scale;
    root.add(band);
  }
  const pommel = new THREE.Mesh(new THREE.CylinderGeometry(0.023 * scale, 0.018 * scale, 0.028 * scale, 10), guardMat);
  pommel.position.y = -0.185 * scale;
  root.add(pommel);

  // 조각 코등이(츠바)
  const tsuba = new THREE.Mesh(new THREE.CylinderGeometry(0.056 * scale, 0.056 * scale, 0.014 * scale, 16), guardMat);
  tsuba.scale.set(1.0, 1.0, 0.78);
  tsuba.position.y = 0.065 * scale;
  root.add(tsuba);
  const tsubaRim = new THREE.Mesh(new THREE.TorusGeometry(0.054 * scale, 0.006 * scale, 8, 20), guardMat);
  tsubaRim.rotation.x = Math.PI * 0.5;
  tsubaRim.scale.set(1.0, 0.78, 1.0);
  tsubaRim.position.y = 0.065 * scale;
  root.add(tsubaRim);

  // 유려하게 휘어진 다층 칼날 (칼등 + 빛나는 칼날 에지 + 뾰족한 검끝)
  const segs = 10;
  const bladeLen = 0.86 * scale;
  for (let i = 0; i < segs; i++) {
    const t0 = i / segs, t1 = (i + 1) / segs;
    const tm = (t0 + t1) * 0.5;
    const h = bladeLen / segs;
    const w = (0.044 * (1 - 0.34 * tm) * Math.min(1, (1 - tm) * 4.5 + 0.15)) * scale;
    const curveZ = -tm * tm * 0.048 * scale;

    const spine = new THREE.Mesh(new THREE.BoxGeometry(0.011 * scale, h * 1.04, w * 0.65), bladeMat);
    spine.position.set(0, 0.072 * scale + tm * bladeLen, curveZ + w * 0.22);
    spine.rotation.x = tm * 0.10;
    root.add(spine);

    const edge = new THREE.Mesh(new THREE.BoxGeometry(0.005 * scale, h * 1.04, w * 0.52), edgeMat);
    edge.position.set(0, 0.072 * scale + tm * bladeLen, curveZ - w * 0.26);
    edge.rotation.x = tm * 0.10;
    root.add(edge);
  }
  const tip = new THREE.Mesh(new THREE.ConeGeometry(0.016 * scale, 0.10 * scale, 4), edgeMat);
  tip.position.set(0, 0.072 * scale + bladeLen + 0.045 * scale, -0.052 * scale);
  tip.rotation.x = 0.16;
  root.add(tip);

  // 칼날 화염 글로우 오라 (시각 차단 / 궁극기 시 강하게 발광)
  const auraMat = new THREE.MeshBasicMaterial({
    color: 0xff7b36, transparent: true, opacity: 0.0, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide
  });
  const aura = new THREE.Mesh(new THREE.PlaneGeometry(0.11 * scale, bladeLen * 1.05), auraMat);
  aura.position.set(0, 0.072 * scale + bladeLen * 0.52, -0.025 * scale);
  aura.rotation.y = Math.PI * 0.5;
  root.add(aura);

  return { root, hiltMat, guardMat, bladeMat, edgeMat, auraMat };
}

// 고디테일 관절형 3D 캐릭터 & 보스 모델 생성 (아키타입별 전용 갑주·가면·망토·보스 날개/광륜)
function createFighterRig(arch, tintHex) {
  const isFlameBoss = arch === 7;
  const isBellBoss = arch === 6;
  const isBoss = isFlameBoss || isBellBoss;
  const isWarden = arch === 4;
  const isPyro = arch === 2;
  const isSky = arch === 3;
  const scale = isBellBoss ? 1.28 : isFlameBoss ? 1.22 : isWarden ? 1.12 : 1.0;

  const root = new THREE.Group();
  const body = new THREE.Group();
  body.scale.setScalar(scale);
  root.add(body);

  const primaryCol = isFlameBoss ? 0x6b1d1a : isBellBoss ? 0x261f33 : isWarden ? 0x3b4448 : isPyro ? 0x522522 : isSky ? 0x1e4047 : 0x293b44;
  const armorCol = isFlameBoss ? 0xd96b34 : isBellBoss ? 0xb88b48 : isWarden ? 0x7c8786 : isSky ? 0x4fb8b0 : 0x567076;
  const trimCol = isBoss ? 0xffd573 : 0xd8b16a;
  const eyeCol = isFlameBoss ? 0xff9a3d : isBellBoss ? 0xffe27a : isSky ? 0x6ef7e4 : 0xff7847;

  const clothMat = new THREE.MeshStandardMaterial({ color: primaryCol, roughness: 0.72, metalness: 0.18 });
  const armorMat = new THREE.MeshStandardMaterial({ color: armorCol, roughness: 0.30, metalness: 0.80 });
  const trimMat = new THREE.MeshStandardMaterial({ color: trimCol, roughness: 0.25, metalness: 0.88, emissive: isBoss ? 0x442206 : 0x000000, emissiveIntensity: isBoss ? 0.35 : 0 });
  const sashMat = new THREE.MeshStandardMaterial({ color: tintHex || 0xe36749, roughness: 0.55, metalness: 0.22, emissive: 0x000000 });
  const maskMat = new THREE.MeshStandardMaterial({ color: 0xf4ecd8, roughness: 0.28, metalness: 0.22 });
  const eyeMat = new THREE.MeshStandardMaterial({ color: eyeCol, emissive: eyeCol, emissiveIntensity: 2.2, roughness: 0.1 });
  const darkMat = new THREE.MeshStandardMaterial({ color: 0x171f23, roughness: 0.82, metalness: 0.25 });

  const flashMats = [clothMat, armorMat, trimMat, sashMat, maskMat];

  // 그림자 투사 헬퍼
  const addPart = (parent, geo, mat, x, y, z, rx = 0, ry = 0, rz = 0) => {
    const m = new THREE.Mesh(geo, mat);
    m.position.set(x, y, z);
    m.rotation.set(rx, ry, rz);
    m.castShadow = true;
    m.receiveShadow = true;
    parent.add(m);
    return m;
  };

  // 골반 & 허리띠
  const pelvis = new THREE.Group();
  pelvis.position.set(0, 0.92, 0);
  body.add(pelvis);
  addPart(pelvis, new THREE.CylinderGeometry(0.18, 0.21, 0.22, 10), clothMat, 0, 0, 0);
  addPart(pelvis, new THREE.CylinderGeometry(0.22, 0.22, 0.09, 12), sashMat, 0, 0.04, 0);
  addPart(pelvis, new THREE.TorusGeometry(0.215, 0.018, 8, 16), trimMat, 0, 0.05, 0, Math.PI * 0.5);

  // 상체 흉갑 + 견갑 + 등 망토
  const torso = new THREE.Group();
  torso.position.set(0, 0.12, 0);
  pelvis.add(torso);
  addPart(torso, new THREE.CylinderGeometry(0.25, 0.18, 0.44, 10), clothMat, 0, 0.22, 0);
  // 다층 흉갑 플레이트 (전면/후면 입체감)
  addPart(torso, new THREE.BoxGeometry(0.42, 0.34, 0.27), armorMat, 0, 0.27, -0.02);
  addPart(torso, new THREE.BoxGeometry(0.32, 0.12, 0.30), trimMat, 0, 0.34, -0.02);
  addPart(torso, new THREE.BoxGeometry(0.12, 0.30, 0.31), sashMat, 0, 0.23, -0.02);
  // 목 깃
  addPart(torso, new THREE.CylinderGeometry(0.11, 0.15, 0.12, 10), darkMat, 0, 0.48, 0);

  // 좌우 곡선 견갑(어깨 장갑)
  for (const s of [-1, 1]) {
    const pSize = isWarden || isBoss ? 0.17 : 0.125;
    addPart(torso, new THREE.SphereGeometry(pSize, 12, 10, 0, Math.PI * 2, 0, Math.PI * 0.62), armorMat, s * 0.29, 0.42, 0, 0, 0, -s * 0.35);
    addPart(torso, new THREE.TorusGeometry(pSize * 0.92, 0.016, 6, 14), trimMat, s * 0.29, 0.39, 0, Math.PI * 0.5, -s * 0.35, 0);
  }

  // 등 뒤 펄럭이는 2단 망토 (물리감 있게 흔들림)
  const cape = new THREE.Group();
  cape.position.set(0, 0.44, 0.14);
  torso.add(cape);
  addPart(cape, new THREE.BoxGeometry(0.46, 0.72, 0.028), sashMat, 0, -0.36, 0.05, 0.14);
  addPart(cape, new THREE.BoxGeometry(0.48, 0.06, 0.032), trimMat, 0, -0.71, 0.10, 0.14);

  // 머리 & 조각 도자기 가면 + 발광 안광 (-Z 방향이 정면!)
  const head = new THREE.Group();
  head.position.set(0, 0.56, 0);
  torso.add(head);
  addPart(head, new THREE.SphereGeometry(0.15, 14, 12), darkMat, 0, 0.12, 0.01);
  // 매끈한 동양 도자기 가면 (-Z 전면)
  const mask = addPart(head, new THREE.SphereGeometry(0.142, 14, 12, 0, Math.PI * 2, 0.2, Math.PI * 0.78), maskMat, 0, 0.11, -0.035);
  mask.scale.set(0.88, 1.08, 0.72);
  // 빛나는 두 눈매
  for (const s of [-1, 1]) {
    addPart(head, new THREE.BoxGeometry(0.052, 0.018, 0.02), eyeMat, s * 0.052, 0.125, -0.132, 0, s * 0.18, s * 0.16);
  }
  // 머리띠 / 상투
  addPart(head, new THREE.TorusGeometry(0.145, 0.022, 8, 18), sashMat, 0, 0.175, 0, Math.PI * 0.5);
  addPart(head, new THREE.SphereGeometry(0.065, 10, 8), darkMat, 0, 0.27, 0.05);

  // 보스 / 정예 전용 걸작 장식
  const bossWings = [];
  let bossHalo = null;
  if (isFlameBoss) {
    // 천공의 염제: 황금 봉황관 + 6매 HDR 발광 불꽃 날개!
    addPart(head, new THREE.ConeGeometry(0.045, 0.30, 6), trimMat, 0, 0.34, -0.02, -0.15);
    for (const s of [-1, 1]) {
      addPart(head, new THREE.ConeGeometry(0.032, 0.26, 6), eyeMat, s * 0.11, 0.30, -0.01, -0.1, 0, -s * 0.45);
      for (let k = 0; k < 3; k++) {
        const wGrp = new THREE.Group();
        wGrp.position.set(s * 0.16, 0.38 - k * 0.08, 0.15);
        torso.add(wGrp);
        const wMat = new THREE.MeshStandardMaterial({
          color: k === 0 ? 0xffb347 : 0xff5a2c,
          emissive: k === 0 ? 0xff942e : 0xe6361c,
          emissiveIntensity: 1.85, roughness: 0.25, side: THREE.DoubleSide
        });
        const feather = new THREE.Mesh(new THREE.ConeGeometry(0.11 - k * 0.015, 0.92 - k * 0.14, 4), wMat);
        feather.position.set(s * (0.42 - k * 0.04), 0.12 - k * 0.06, 0.22);
        feather.rotation.set(0.32, 0, -s * (1.18 + k * 0.22));
        wGrp.add(feather);
        bossWings.push({ grp: wGrp, side: s, idx: k });
      }
    }
  } else if (isBellBoss) {
    // 최종 보스 무감각의 종지기: 황금 쌍뿔관 + 회전하는 3중 신성 광륜!
    for (const s of [-1, 1]) {
      addPart(head, new THREE.ConeGeometry(0.042, 0.36, 8), trimMat, s * 0.13, 0.33, -0.02, -0.1, 0, -s * 0.42);
    }
    bossHalo = new THREE.Group();
    bossHalo.position.set(0, 0.56, 0.26);
    torso.add(bossHalo);
    const haloMat = new THREE.MeshStandardMaterial({ color: 0xffdf7a, emissive: 0xffaa33, emissiveIntensity: 2.0, roughness: 0.2, metalness: 0.9 });
    bossHalo.add(new THREE.Mesh(new THREE.TorusGeometry(0.46, 0.024, 10, 32), haloMat));
    bossHalo.add(new THREE.Mesh(new THREE.TorusGeometry(0.33, 0.014, 8, 24), haloMat));
    for (let k = 0; k < 8; k++) {
      const a = (Math.PI * 2 * k) / 8;
      const spk = new THREE.Mesh(new THREE.OctahedronGeometry(0.042, 0), haloMat);
      spk.position.set(Math.cos(a) * 0.46, Math.sin(a) * 0.46, 0);
      bossHalo.add(spk);
    }
  } else if (isSky) {
    // 비천 쌍검: 날렵한 삿갓!
    addPart(head, new THREE.ConeGeometry(0.30, 0.13, 14), armorMat, 0, 0.26, 0);
  }

  // 좌우 관절 팔 (어깨 피벗 → 상완 + 건틀렛 + 오른손 장검)
  const rightArm = new THREE.Group();
  rightArm.position.set(0.30, 0.38, 0);
  torso.add(rightArm);
  addPart(rightArm, new THREE.CylinderGeometry(0.068, 0.056, 0.32, 8), clothMat, 0, -0.14, 0);
  addPart(rightArm, new THREE.CylinderGeometry(0.062, 0.048, 0.28, 8), armorMat, 0, -0.40, -0.06, 0.35);
  const katana = createKatanaModel(isBoss ? 1.15 : 1.0);
  katana.root.position.set(0, -0.52, -0.14);
  katana.root.rotation.set(-Math.PI * 0.42, 0, 0);
  rightArm.add(katana.root);

  const leftArm = new THREE.Group();
  leftArm.position.set(-0.30, 0.38, 0);
  torso.add(leftArm);
  addPart(leftArm, new THREE.CylinderGeometry(0.068, 0.056, 0.32, 8), clothMat, 0, -0.14, 0);
  addPart(leftArm, new THREE.CylinderGeometry(0.062, 0.048, 0.28, 8), armorMat, 0, -0.40, -0.05, 0.28);
  let offKatana = null;
  if (isFlameBoss || isSky) {
    offKatana = createKatanaModel(0.88);
    offKatana.root.position.set(0, -0.50, -0.12);
    offKatana.root.rotation.set(-Math.PI * 0.42, 0, 0);
    leftArm.add(offKatana.root);
  }

  // 좌우 관절 다리 (허벅지 + 무릎 보호대 + 정강이 갑주 + 부츠)
  const makeLeg = (sx) => {
    const leg = new THREE.Group();
    leg.position.set(sx * 0.13, -0.06, 0);
    pelvis.add(leg);
    addPart(leg, new THREE.CylinderGeometry(0.095, 0.072, 0.44, 9), clothMat, 0, -0.22, 0);
    addPart(leg, new THREE.SphereGeometry(0.078, 8, 8), armorMat, 0, -0.44, -0.03);
    addPart(leg, new THREE.CylinderGeometry(0.072, 0.054, 0.40, 9), armorMat, 0, -0.64, 0);
    addPart(leg, new THREE.BoxGeometry(0.11, 0.09, 0.21), darkMat, 0, -0.84, -0.04);
    return leg;
  };
  const leftLeg = makeLeg(-1);
  const rightLeg = makeLeg(1);

  // 적 공격 직전 3D 패링 예고 수축 링 + 칼끝 십자 플레어!
  const tellRingMat = new THREE.MeshBasicMaterial({ color: 0xffe066, transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide });
  const tellRing = new THREE.Mesh(new THREE.RingGeometry(0.28, 0.36, 24), tellRingMat);
  tellRing.position.set(0, 1.38 * scale, -0.55 * scale);
  root.add(tellRing);

  // V 잔향 표식 회전 황금 다이아몬드 링 (벽/암전 투시 depthTest: false)
  const markMat = new THREE.MeshBasicMaterial({ color: 0xffd566, transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthTest: false, depthWrite: false, side: THREE.DoubleSide });
  const markRing = new THREE.Mesh(new THREE.TorusGeometry(0.58 * scale, 0.025, 6, 4), markMat);
  markRing.position.set(0, 1.15 * scale, 0);
  markRing.rotation.x = Math.PI * 0.5;
  root.add(markRing);

  // 패링 당해 경직(스턴) 시 머리 위 회전 링
  const stunMat = new THREE.MeshBasicMaterial({ color: 0xffe478, transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false });
  const stunRing = new THREE.Mesh(new THREE.TorusGeometry(0.32 * scale, 0.022, 6, 18), stunMat);
  stunRing.position.set(0, 2.08 * scale, 0);
  stunRing.rotation.x = Math.PI * 0.5;
  root.add(stunRing);

  // 화상 상태 발광 오라
  const burnMat = new THREE.MeshBasicMaterial({ color: 0xff6b2b, transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide });
  const burnAura = new THREE.Mesh(new THREE.CylinderGeometry(0.35 * scale, 0.45 * scale, 1.3 * scale, 10, 1, true), burnMat);
  burnAura.position.set(0, 0.9 * scale, 0);
  root.add(burnAura);

  // 시각 2단(음파 잔상) 전용 네온 와이어 실루엣
  const echoMat = new THREE.MeshBasicMaterial({ color: 0x7ef5e2, wireframe: true, transparent: true, opacity: 0, depthWrite: false });
  const echoShell = new THREE.Mesh(new THREE.CapsuleGeometry(0.34 * scale, 1.1 * scale, 4, 10), echoMat);
  echoShell.position.set(0, 0.98 * scale, 0);
  root.add(echoShell);

  return {
    root, body, pelvis, torso, head, cape, rightArm, leftArm, leftLeg, rightLeg,
    katana, bossWings, bossHalo, flashMats,
    tellRing, tellRingMat, markRing, markMat, stunRing, stunMat, burnAura, burnMat, echoShell, echoMat,
    arch, scale
  };
}

// 1인칭 오버워치 겐지급 양손 + 장검 + 패링 방어막 + 1인칭 슬래시 아크 뷰모델
function createFirstPersonViewModel() {
  const scene = new THREE.Scene();
  const camera = new THREE.PerspectiveCamera(64, 1200 / 720, 0.05, 12);
  scene.add(new THREE.HemisphereLight(0xcde2e8, 0x262a2e, 1.3));
  const key = new THREE.DirectionalLight(0xfff0d4, 2.1);
  key.position.set(1.2, 2.4, 1.5);
  scene.add(key);
  const rim = new THREE.PointLight(0xff8442, 1.4, 4);
  rim.position.set(-0.6, 0.3, -0.5);
  scene.add(rim);

  // 오른손 & 검 피벗
  const rightHand = new THREE.Group();
  scene.add(rightHand);

  const armMat = new THREE.MeshStandardMaterial({ color: 0x24343c, roughness: 0.55, metalness: 0.4 });
  const gauntMat = new THREE.MeshStandardMaterial({ color: 0x4b6469, roughness: 0.28, metalness: 0.82 });
  const trimMat = new THREE.MeshStandardMaterial({ color: 0xd9b36c, roughness: 0.25, metalness: 0.9 });

  const forearm = new THREE.Mesh(new THREE.CylinderGeometry(0.048, 0.062, 0.42, 10), armMat);
  forearm.position.set(0.06, -0.18, 0.16);
  forearm.rotation.set(0.75, 0, -0.22);
  rightHand.add(forearm);

  const gauntlet = new THREE.Mesh(new THREE.CylinderGeometry(0.053, 0.056, 0.22, 10), gauntMat);
  gauntlet.position.set(0.03, -0.09, 0.08);
  gauntlet.rotation.set(0.75, 0, -0.22);
  rightHand.add(gauntlet);

  const cuff = new THREE.Mesh(new THREE.TorusGeometry(0.053, 0.008, 6, 14), trimMat);
  cuff.position.set(0.015, -0.035, 0.03);
  cuff.rotation.set(1.2, 0, -0.2);
  rightHand.add(cuff);

  const katana = createKatanaModel(1.0);
  katana.root.position.set(0, 0.02, -0.02);
  rightHand.add(katana.root);

  // 정밀 패링 / 튕겨내기 시 검 앞에 전개되는 육각 에너지 방어막!
  const parryShieldMat = new THREE.MeshBasicMaterial({
    color: 0x7ef7e6, transparent: true, opacity: 0.0, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide
  });
  const parryShield = new THREE.Mesh(new THREE.CircleGeometry(0.34, 6), parryShieldMat);
  parryShield.position.set(0, -0.02, -0.68);
  scene.add(parryShield);
  const parryRingMat = new THREE.MeshBasicMaterial({
    color: 0xffe485, transparent: true, opacity: 0.0, blending: THREE.AdditiveBlending, depthWrite: false
  });
  const parryRing = new THREE.Mesh(new THREE.TorusGeometry(0.35, 0.014, 6, 6), parryRingMat);
  parryRing.position.set(0, -0.02, -0.67);
  scene.add(parryRing);

  // 1인칭 대형 3D 초승달 슬래시 아크 (1/2/3타 검격 궤적!)
  const fpSlashMat = new THREE.MeshBasicMaterial({
    color: 0xffa65c, transparent: true, opacity: 0.0, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide
  });
  const fpSlash = new THREE.Mesh(createSlashGeometry(0.28, 0.62, Math.PI * 0.92, 24), fpSlashMat);
  fpSlash.position.set(0, -0.05, -0.82);
  scene.add(fpSlash);

  // 왼손 (업화 시전 화염구 / 청각·질풍참 비취 기류 소용돌이)
  const leftHand = new THREE.Group();
  scene.add(leftHand);
  const lArm = new THREE.Mesh(new THREE.CylinderGeometry(0.044, 0.056, 0.36, 10), armMat);
  lArm.position.set(-0.05, -0.16, 0.14);
  lArm.rotation.set(0.85, 0, 0.25);
  leftHand.add(lArm);
  const lPalm = new THREE.Mesh(new THREE.BoxGeometry(0.085, 0.04, 0.095), gauntMat);
  leftHand.add(lPalm);

  const castOrbMat = new THREE.MeshBasicMaterial({ color: 0xff8438, transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false });
  const castOrb = new THREE.Mesh(new THREE.IcosahedronGeometry(0.068, 2), castOrbMat);
  castOrb.position.set(0, 0.08, -0.05);
  leftHand.add(castOrb);

  const windSwirlMat = new THREE.MeshBasicMaterial({ color: 0x74f2e0, transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false });
  const windSwirl = new THREE.Mesh(new THREE.TorusGeometry(0.085, 0.010, 6, 20), windSwirlMat);
  windSwirl.position.set(0, 0.07, -0.04);
  windSwirl.rotation.x = Math.PI * 0.42;
  leftHand.add(windSwirl);

  return {
    scene, camera, rim, rightHand, leftHand, katana,
    parryShield, parryShieldMat, parryRing, parryRingMat,
    fpSlash, fpSlashMat, castOrb, castOrbMat, windSwirl, windSwirlMat
  };
}

export class GpuRenderer3D {
  constructor(canvas) {
    this.canvas = canvas;
    this.ready = false;
    this.venues = [];
    this.currentSite = -1;
    this.venueGroup = null;
    this.brazierLights = [];
    this.brazierFlames = [];
    this.flags = [];
    this.motes = null;
    this.skyMesh = null;
    this.foeRigs = new Map();
    this.flameMeshes = new Map();
    this.vfxList = [];
    this.seenEvents = new Set();
    this.lastEventClean = 0;

    // WebGL 2.0 Renderer + ACESFilmic + PCFSoftShadowMap
    this.renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance', alpha: false });
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
    this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
    this.renderer.toneMappingExposure = 1.15;
    this.renderer.shadowMap.enabled = true;
    this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    this.renderer.autoClear = false;

    this.scene = new THREE.Scene();
    this.scene.background = new THREE.Color(0x0b1215);
    this.camera = new THREE.PerspectiveCamera(58, 1200 / 720, 0.08, 180);
    this.camera.rotation.order = 'YXZ';

    // 기본 라이팅 리그 (전장별 동적 색온도 조정)
    this.hemiLight = new THREE.HemisphereLight(0xd9e8ec, 0x2c3438, 0.95);
    this.scene.add(this.hemiLight);

    this.sunLight = new THREE.DirectionalLight(0xffe1b8, 2.3);
    this.sunLight.position.set(14, 22, -16);
    this.sunLight.castShadow = true;
    this.sunLight.shadow.mapSize.set(1024, 1024);
    this.sunLight.shadow.camera.near = 2;
    this.sunLight.shadow.camera.far = 65;
    this.sunLight.shadow.camera.left = -18;
    this.sunLight.shadow.camera.right = 18;
    this.sunLight.shadow.camera.top = 18;
    this.sunLight.shadow.camera.bottom = -18;
    this.sunLight.shadow.bias = -0.0008;
    this.scene.add(this.sunLight);

    this.rimLight = new THREE.DirectionalLight(0x64b8c8, 0.7);
    this.rimLight.position.set(-12, 10, 14);
    this.scene.add(this.rimLight);

    // 플레이어 동적 화염/궁극기 포인트 라이트
    this.playerLight = new THREE.PointLight(0xff7d3c, 0, 9);
    this.scene.add(this.playerLight);

    // HDR Bloom Post-Processing Pipeline
    this.composer = new EffectComposer(this.renderer);
    this.renderPass = new RenderPass(this.scene, this.camera);
    this.bloomPass = new UnrealBloomPass(new THREE.Vector2(1200, 720), 0.52, 0.42, 0.80);
    this.outputPass = new OutputPass();
    this.composer.addPass(this.renderPass);
    this.composer.addPass(this.bloomPass);
    this.composer.addPass(this.outputPass);

    this.textures = makePbrTextures();
    this.slashGeo = createSlashGeometry(0.55, 1.45, Math.PI * 0.95, 22);
    this.vm = createFirstPersonViewModel();

    this.resize();
    if (typeof ResizeObserver !== 'undefined') {
      new ResizeObserver(() => this.resize()).observe(canvas.parentElement || canvas);
    }
    window.addEventListener('resize', () => this.resize());
    this.ready = true;
  }

  resize() {
    const parent = this.canvas.parentElement || this.canvas;
    const w = Math.max(320, parent.clientWidth || 1200);
    const h = Math.max(180, parent.clientHeight || 720);
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    this.renderer.setPixelRatio(dpr);
    this.renderer.setSize(w, h, false);
    this.composer.setSize(w, h);
    this.bloomPass.setSize(w, h);
    this.camera.aspect = w / h;
    this.camera.updateProjectionMatrix();
    this.vm.camera.aspect = w / h;
    this.vm.camera.updateProjectionMatrix();
  }

  setVenues(list) {
    this.venues = list || [];
  }

  // 전장별 고디테일 3D PBR 맵 빌드 (C# 물리 좌표계 z -> -z 완벽 정합!)
  ensureVenue(site) {
    if (this.currentSite === site && this.venueGroup) return;
    this.currentSite = site;
    if (this.venueGroup) {
      this.scene.remove(this.venueGroup);
      this.venueGroup = null;
    }
    this.brazierLights = [];
    this.brazierFlames = [];
    this.flags = [];
    this.motes = null;
    this.skyMesh = null;

    const spec = this.venues[site] || { r: 10.8, cover: [] };
    const rad = spec.r || 10.8;
    const grp = new THREE.Group();
    this.venueGroup = grp;
    this.scene.add(grp);

    const isBell = site === 3;
    const isHarbor = site === 4;
    const isFlood = site === 2;
    const tex = this.textures;

    // 1) 전장별 스카이·조명·안개 세팅
    if (isBell) {
      this.scene.fog = new THREE.FogExp2(0x472f3b, 0.017);
      this.hemiLight.color.setHex(0xffd2a6);
      this.hemiLight.groundColor.setHex(0x2a2538);
      this.hemiLight.intensity = 1.05;
      this.sunLight.color.setHex(0xffa764);
      this.sunLight.intensity = 2.8;
      this.sunLight.position.set(-16, 13, 18);
      this.rimLight.color.setHex(0x6e85c9);
      this.rimLight.intensity = 0.85;
      const sky = new THREE.Mesh(
        new THREE.SphereGeometry(95, 32, 20),
        new THREE.MeshBasicMaterial({ map: tex.skySunset, side: THREE.BackSide, fog: false })
      );
      grp.add(sky);
      this.skyMesh = sky;
    } else if (isHarbor) {
      this.scene.fog = new THREE.FogExp2(0x203038, 0.012);
      this.hemiLight.color.setHex(0x9ac4cc);
      this.hemiLight.groundColor.setHex(0x162228);
      this.hemiLight.intensity = 0.95;
      this.sunLight.color.setHex(0xffd8b0);
      this.sunLight.intensity = 2.0;
      this.sunLight.position.set(22, 26, 14);
      this.scene.background = new THREE.Color(0x1c2b33);
    } else {
      // 실내 사이버-동양 성소 음향 시험실 (0, 1, 2)
      const tintFog = site === 1 ? 0x162426 : site === 2 ? 0x15252b : 0x182024;
      this.scene.fog = new THREE.FogExp2(tintFog, 0.022);
      this.scene.background = new THREE.Color(tintFog);
      this.hemiLight.color.setHex(site === 1 ? 0x9cebd8 : 0xd4e2e8);
      this.hemiLight.groundColor.setHex(0x1c2428);
      this.hemiLight.intensity = 0.95;
      this.sunLight.color.setHex(site === 1 ? 0xc2ffe8 : 0xffe8c4);
      this.sunLight.intensity = 2.2;
      this.sunLight.position.set(6, 18, -8);
      this.rimLight.color.setHex(0xee7956);
      this.rimLight.intensity = 0.65;
    }

    // 2) 바닥 메쉬 (PBR + 노말/범프)
    const floorTex = isBell ? tex.stoneColor.clone() : tex.metalColor.clone();
    const floorBump = isBell ? tex.stoneBump.clone() : tex.metalBump.clone();
    floorTex.needsUpdate = floorBump.needsUpdate = true;
    const rep = isHarbor ? 18 : 6;
    floorTex.repeat.set(rep, rep);
    floorBump.repeat.set(rep, rep);

    const floorMat = new THREE.MeshStandardMaterial({
      map: floorTex, bumpMap: floorBump, bumpScale: 0.04,
      roughness: isFlood ? 0.16 : isBell ? 0.62 : 0.36,
      metalness: isBell ? 0.18 : 0.45
    });
    const floorMesh = new THREE.Mesh(new THREE.CylinderGeometry(rad + 0.4, rad + 0.5, 0.4, 64), floorMat);
    floorMesh.position.y = -0.2;
    floorMesh.receiveShadow = true;
    grp.add(floorMesh);

    // 중앙 진법 / 제단 발광 링
    const goldRingMat = new THREE.MeshStandardMaterial({
      color: 0xf5ce7a, emissive: isBell ? 0xee7956 : 0x5ad2c5, emissiveIntensity: 0.85, roughness: 0.25, metalness: 0.9
    });
    for (const rr of [1.52, 3.20, rad - 1.2]) {
      const rMesh = new THREE.Mesh(new THREE.RingGeometry(rr - 0.055, rr + 0.055, 64), goldRingMat);
      rMesh.rotation.x = -Math.PI * 0.5;
      rMesh.position.y = 0.012;
      grp.add(rMesh);
    }

    // 침수 시험실(site=2) 거울 반사 수면
    if (isFlood) {
      const water = new THREE.Mesh(
        new THREE.CircleGeometry(rad + 0.1, 48),
        new THREE.MeshPhysicalMaterial({ color: 0x1b4d52, roughness: 0.08, metalness: 0.15, transparent: true, opacity: 0.48, clearcoat: 1.0 })
      );
      water.rotation.x = -Math.PI * 0.5;
      water.position.y = 0.025;
      grp.add(water);
    }

    // 3) 물리 엄폐물/기둥 (C# Venue.All[site].Cover와 1mm 오차 없이 일치!)
    const pillarTex = isBell ? tex.stoneColor : tex.metalColor;
    const pillarBump = isBell ? tex.stoneBump : tex.metalBump;
    const pillarMat = new THREE.MeshStandardMaterial({
      map: pillarTex, bumpMap: pillarBump, bumpScale: 0.035,
      color: isBell ? 0x9fa8ae : 0x8ea0a6, roughness: 0.45, metalness: isBell ? 0.25 : 0.55
    });
    const capMat = new THREE.MeshStandardMaterial({ color: 0x38454b, roughness: 0.35, metalness: 0.72 });
    const runeMat = new THREE.MeshStandardMaterial({
      color: 0xffd578, emissive: isBell ? 0xf58442 : 0x62e8d4, emissiveIntensity: 1.5, roughness: 0.2
    });

    for (const c of (spec.cover || [])) {
      const [cx, cz, cw, cd, ch] = c;
      const g = new THREE.Group();
      g.position.set(cx, 0, -cz); // z -> -z 변환!

      const bodyGeo = site === 2
        ? new THREE.CylinderGeometry(cw * 1.08, cw * 1.08, ch - 0.16, 8)
        : new THREE.BoxGeometry(cw * 2 - 0.06, ch - 0.24, cd * 2 - 0.06);
      const body = new THREE.Mesh(bodyGeo, pillarMat);
      body.position.y = (ch - 0.24) * 0.5 + 0.12;
      body.castShadow = true;
      body.receiveShadow = true;
      g.add(body);

      // 기단 & 상단 캡 + 발광 룬 띠
      const base = new THREE.Mesh(new THREE.BoxGeometry(cw * 2 + 0.04, 0.16, cd * 2 + 0.04), capMat);
      base.position.y = 0.08;
      base.castShadow = base.receiveShadow = true;
      g.add(base);

      const top = new THREE.Mesh(new THREE.BoxGeometry(cw * 2 + 0.08, 0.16, cd * 2 + 0.08), capMat);
      top.position.y = ch - 0.08;
      top.castShadow = top.receiveShadow = true;
      g.add(top);

      const rune = new THREE.Mesh(new THREE.BoxGeometry(cw * 2 + 0.01, 0.07, cd * 2 + 0.01), runeMat);
      rune.position.y = Math.min(ch - 0.35, 1.45);
      g.add(rune);
      grp.add(g);
    }

    // 4) 전장별 고유 건축 디테일
    if (isBell) {
      this.buildBellCourtDetails(grp, rad, tex);
    } else if (!isHarbor) {
      this.buildChamberDetails(grp, rad, site, tex);
    } else {
      // 안개 부두 광활한 해수면
      const sea = new THREE.Mesh(
        new THREE.CircleGeometry(140, 48),
        new THREE.MeshStandardMaterial({ color: 0x16333e, roughness: 0.18, metalness: 0.65 })
      );
      sea.rotation.x = -Math.PI * 0.5;
      sea.position.y = -0.55;
      grp.add(sea);
    }

    // 5) 대기 부유 파티클 (낙엽·불티·빛먼지)
    const count = isBell ? 140 : 100;
    const pGeo = new THREE.BufferGeometry();
    const pPos = new Float32Array(count * 3);
    for (let i = 0; i < count; i++) {
      const a = Math.random() * Math.PI * 2;
      const r = Math.sqrt(Math.random()) * (rad + 3);
      pPos[i * 3] = Math.cos(a) * r;
      pPos[i * 3 + 1] = 0.4 + Math.random() * 6.5;
      pPos[i * 3 + 2] = Math.sin(a) * r;
    }
    pGeo.setAttribute('position', new THREE.BufferAttribute(pPos, 3));
    const pMat = new THREE.PointsMaterial({
      color: isBell ? 0xffae5e : 0x9cf0e2, size: isBell ? 0.10 : 0.075,
      transparent: true, opacity: 0.78, blending: THREE.AdditiveBlending, depthWrite: false
    });
    this.motes = new THREE.Points(pGeo, pMat);
    grp.add(this.motes);
  }

  // 낙조의 종루 랜드마크 (청동 화로 4기 + 단청 종각 & 범종 + 절벽 소나무 + 깃발 + 석조 난간)
  buildBellCourtDetails(grp, rad, tex) {
    const stoneMat = new THREE.MeshStandardMaterial({ map: tex.stoneColor, color: 0x76808a, roughness: 0.65, metalness: 0.2 });
    const woodMat = new THREE.MeshStandardMaterial({ map: tex.woodColor, roughness: 0.55, metalness: 0.12 });
    const roofMat = new THREE.MeshStandardMaterial({ color: 0x2c3e4c, roughness: 0.42, metalness: 0.45 });
    const brassMat = new THREE.MeshStandardMaterial({ color: 0xd4a45a, roughness: 0.28, metalness: 0.88 });

    // 제단 외곽 석조 기단벽
    const cliff = new THREE.Mesh(new THREE.CylinderGeometry(rad + 0.35, rad + 1.4, 5.5, 48), stoneMat);
    cliff.position.y = -2.95;
    grp.add(cliff);

    // 외곽 석조 난간 기둥 36개 & 난간대
    const railCount = 36;
    for (let i = 0; i < railCount; i++) {
      const a = (Math.PI * 2 * i) / railCount;
      const px = Math.sin(a) * (rad + 0.15), pz = Math.cos(a) * (rad + 0.15);
      const post = new THREE.Mesh(new THREE.CylinderGeometry(0.08, 0.11, 0.82, 8), stoneMat);
      post.position.set(px, 0.41, pz);
      post.castShadow = true;
      grp.add(post);
      const finial = new THREE.Mesh(new THREE.SphereGeometry(0.085, 8, 6), brassMat);
      finial.position.set(px, 0.86, pz);
      grp.add(finial);
    }
    const railRing = new THREE.Mesh(new THREE.TorusGeometry(rad + 0.15, 0.055, 8, 48), woodMat);
    railRing.rotation.x = Math.PI * 0.5;
    railRing.position.y = 0.62;
    grp.add(railRing);

    // 4방향 활활 타오르는 청동 화로 (실시간 깜박이는 불빛!)
    for (let i = 0; i < 4; i++) {
      const a = Math.PI * 0.25 + (Math.PI * 0.5 * i);
      const bx = Math.sin(a) * (rad - 0.65), bz = Math.cos(a) * (rad - 0.65);
      const bowl = new THREE.Mesh(new THREE.CylinderGeometry(0.42, 0.22, 0.55, 12), brassMat);
      bowl.position.set(bx, 0.62, bz);
      bowl.castShadow = true;
      grp.add(bowl);
      const stand = new THREE.Mesh(new THREE.CylinderGeometry(0.18, 0.32, 0.42, 10), stoneMat);
      stand.position.set(bx, 0.21, bz);
      grp.add(stand);

      const fMat = new THREE.MeshBasicMaterial({ color: 0xff8a30, transparent: true, opacity: 0.92, blending: THREE.AdditiveBlending });
      const flame = new THREE.Mesh(new THREE.ConeGeometry(0.28, 0.82, 8), fMat);
      flame.position.set(bx, 1.24, bz);
      grp.add(flame);
      const core = new THREE.Mesh(new THREE.ConeGeometry(0.14, 0.52, 6), new THREE.MeshBasicMaterial({ color: 0xfff0aa }));
      core.position.set(bx, 1.12, bz);
      grp.add(core);
      this.brazierFlames.push({ flame, core, phase: i * 1.7 });

      const pt = new THREE.PointLight(0xff7828, 3.2, 11);
      pt.position.set(bx, 1.75, bz);
      grp.add(pt);
      this.brazierLights.push({ light: pt, phase: i * 1.7 });
    }

    // 웅장한 동양 단청 종각 3채 (정면 메인 종각에 거대 청동 범종!)
    for (let i = 0; i < 3; i++) {
      const a = 0.22 + (Math.PI * 2 * i) / 3;
      const pav = new THREE.Group();
      pav.position.set(Math.sin(a) * (rad + 3.4), 0, -Math.cos(a) * (rad + 3.4));
      pav.rotation.y = -a;
      const w = i === 0 ? 3.5 : 2.7, h = i === 0 ? 5.2 : 3.8;

      const deck = new THREE.Mesh(new THREE.BoxGeometry(w * 2.2, 1.8, 4.0), stoneMat);
      deck.position.y = -0.9;
      pav.add(deck);
      for (const sx of [-1, 1]) {
        for (const sz of [-1, 1]) {
          const col = new THREE.Mesh(new THREE.CylinderGeometry(0.18, 0.22, h, 10), woodMat);
          col.position.set(sx * (w - 0.4), h * 0.5, sz * 1.0);
          col.castShadow = true;
          pav.add(col);
        }
      }
      // 2층 기와 지붕
      const roof1 = new THREE.Mesh(new THREE.ConeGeometry(w * 1.42, 1.9, 4), roofMat);
      roof1.position.y = h + 0.95;
      roof1.rotation.y = Math.PI * 0.25;
      roof1.scale.set(1.15, 1.0, 0.72);
      pav.add(roof1);
      const ridge = new THREE.Mesh(new THREE.BoxGeometry(w * 1.7, 0.16, 0.16), brassMat);
      ridge.position.y = h + 1.88;
      pav.add(ridge);

      if (i === 0) {
        // 거대 청동 범종
        const bell = new THREE.Mesh(new THREE.CylinderGeometry(0.68, 1.18, 2.2, 20), brassMat);
        bell.position.y = 3.0;
        pav.add(bell);
        const bellTop = new THREE.Mesh(new THREE.SphereGeometry(0.68, 16, 10, 0, Math.PI * 2, 0, Math.PI * 0.5), brassMat);
        bellTop.position.y = 4.1;
        pav.add(bellTop);
      } else {
        // 발광 청사초롱
        const lMat = new THREE.MeshBasicMaterial({ color: 0xffd278 });
        for (const sx of [-1, 1]) {
          const lantern = new THREE.Mesh(new THREE.CylinderGeometry(0.20, 0.16, 0.45, 10), lMat);
          lantern.position.set(sx * (w - 0.6), h - 0.55, 1.15);
          pav.add(lantern);
        }
      }
      grp.add(pav);
    }

    // 절벽 소나무 5그루 & 펄럭이는 깃발 3개
    const pineMat = new THREE.MeshStandardMaterial({ color: 0x26423c, roughness: 0.85 });
    for (let i = 0; i < 5; i++) {
      const a = 0.92 + (Math.PI * 2 * i) / 5;
      const tGrp = new THREE.Group();
      tGrp.position.set(Math.sin(a) * (rad + 2.1), -0.4, -Math.cos(a) * (rad + 2.1));
      const trunk = new THREE.Mesh(new THREE.CylinderGeometry(0.14, 0.26, 4.2, 8), woodMat);
      trunk.position.y = 2.1;
      trunk.rotation.z = 0.12 * (i % 2 === 0 ? 1 : -1);
      tGrp.add(trunk);
      for (let k = 0; k < 3; k++) {
        const crown = new THREE.Mesh(new THREE.DodecahedronGeometry(1.45 - k * 0.28, 1), pineMat);
        crown.scale.set(1.4, 0.45, 1.3);
        crown.position.set(0.35 * (k - 1), 3.3 + k * 0.72, 0.2 * (k % 2 === 0 ? 1 : -1));
        tGrp.add(crown);
      }
      grp.add(tGrp);
    }

    const flagCols = [0xe36749, 0x419c96, 0xee9b4b];
    for (let i = 0; i < 3; i++) {
      const a = -0.35 + (Math.PI * 2 * i) / 3;
      const fx = Math.sin(a) * (rad - 0.2), fz = -Math.cos(a) * (rad - 0.2);
      const pole = new THREE.Mesh(new THREE.CylinderGeometry(0.04, 0.05, 3.8, 8), brassMat);
      pole.position.set(fx, 1.9, fz);
      grp.add(pole);
      const flag = new THREE.Mesh(
        new THREE.PlaneGeometry(0.65, 1.5, 4, 8),
        new THREE.MeshStandardMaterial({ color: flagCols[i], roughness: 0.65, side: THREE.DoubleSide })
      );
      flag.position.set(fx + 0.35, 2.85, fz);
      grp.add(flag);
      this.flags.push({ mesh: flag, phase: i * 2.1 });
    }
  }

  // 음향 시험실(0, 1, 2) 성소 벽면 + 천장 채광창 + 볼류메트릭 빛기둥(God Rays)
  buildChamberDetails(grp, rad, site, tex) {
    const wallTex = tex.metalColor.clone();
    wallTex.needsUpdate = true;
    wallTex.repeat.set(12, 2);
    const wallMat = new THREE.MeshStandardMaterial({
      map: wallTex, bumpMap: tex.metalBump, bumpScale: 0.03,
      color: site === 1 ? 0x567a73 : site === 2 ? 0x4d6b73 : 0x627075,
      roughness: 0.42, metalness: 0.55, side: THREE.BackSide
    });
    const wall = new THREE.Mesh(new THREE.CylinderGeometry(rad + 0.45, rad + 0.45, 6.4, 36, 1, true), wallMat);
    wall.position.y = 3.2;
    wall.receiveShadow = true;
    grp.add(wall);

    // 천장 & 중앙 발광 채광창
    const ceil = new THREE.Mesh(
      new THREE.RingGeometry(3.4, rad + 0.6, 48),
      new THREE.MeshStandardMaterial({ color: 0x263238, roughness: 0.6, metalness: 0.4, side: THREE.DoubleSide })
    );
    ceil.rotation.x = Math.PI * 0.5;
    ceil.position.y = 6.35;
    grp.add(ceil);

    const skyGlowCol = site === 1 ? 0xa6ffdf : 0xfff0c8;
    const skylight = new THREE.Mesh(
      new THREE.CircleGeometry(3.45, 36),
      new THREE.MeshBasicMaterial({ color: skyGlowCol, side: THREE.DoubleSide })
    );
    skylight.rotation.x = Math.PI * 0.5;
    skylight.position.y = 6.40;
    grp.add(skylight);

    // 볼류메트릭 갓레이 (천장 채광창에서 중앙 제단으로 쏟아지는 은은한 빛기둥!)
    const rayMat = new THREE.MeshBasicMaterial({
      color: skyGlowCol, transparent: true, opacity: 0.055, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide
    });
    const ray = new THREE.Mesh(new THREE.CylinderGeometry(3.2, 4.4, 6.3, 28, 1, true), rayMat);
    ray.position.y = 3.15;
    grp.add(ray);

    // 벽면 수평 네온/황금 룬 링
    const trimMat = new THREE.MeshBasicMaterial({ color: site === 1 ? 0x70f5d4 : 0xffb366 });
    const ring = new THREE.Mesh(new THREE.TorusGeometry(rad + 0.36, 0.045, 8, 48), trimMat);
    ring.rotation.x = Math.PI * 0.5;
    ring.position.y = 4.25;
    grp.add(ring);
  }

  // 전투 이벤트 발생 시 화려한 3D HDR VFX 생성
  spawnEventVfx(ev) {
    const [id, kind, actor, x, y, z, ex, ey, ez, yaw, age, variant] = ev;
    if (this.seenEvents.has(id)) return;
    this.seenEvents.add(id);

    const wx = x, wy = y, wz = -z;
    const wex = ex, wey = ey, wez = -ez;

    const addVfx = (mesh, life, update) => {
      this.scene.add(mesh);
      this.vfxList.push({ mesh, age, life, update });
    };

    if (kind === SK.FlameSlash) {
      // 날아가는 초대형 3D 화염/황금 초승달 검기!
      const col = variant >= 3 ? 0xffd566 : variant === 2 ? 0xff7038 : 0xffaa5c;
      const mat = new THREE.MeshBasicMaterial({ color: col, transparent: true, opacity: 0.95, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide });
      const mesh = new THREE.Mesh(this.slashGeo, mat);
      mesh.position.set(wx, wy, wz);
      mesh.rotation.y = -yaw + Math.PI * 0.5;
      mesh.scale.setScalar(variant >= 3 ? 1.45 : 1.05);
      addVfx(mesh, 0.34, (m, p) => {
        m.position.set(wx + (wex - wx) * p, wy + (wey - wy) * p, wz + (wez - wz) * p);
        m.scale.setScalar((variant >= 3 ? 1.45 : 1.05) * (1 + p * 0.55));
        mat.opacity = (1 - p) * 0.95;
      });
    } else if (kind === SK.EchoPulse) {
      // V 잔향 충격파: 전방으로 뻗어 나가는 황금·비취 3D 음파 링!
      const grp = new THREE.Group();
      grp.position.set(wx, wy, wz);
      const mats = [];
      for (let k = 0; k < 3; k++) {
        const m = new THREE.MeshBasicMaterial({ color: k === 1 ? 0x7ef5e3 : 0xffd666, transparent: true, opacity: 0.9, blending: THREE.AdditiveBlending, depthWrite: false });
        const ring = new THREE.Mesh(new THREE.TorusGeometry(0.45 + k * 0.25, 0.045, 8, 28), m);
        grp.add(ring);
        mats.push(m);
      }
      grp.rotation.y = -yaw;
      addVfx(grp, 0.42, (g, p) => {
        const dist = p * 9.5;
        g.position.set(wx + Math.sin(yaw) * dist, wy, wz - Math.cos(yaw) * dist);
        g.scale.setScalar(1 + p * 3.8);
        for (const m of mats) m.opacity = (1 - p) * 0.9;
      });
    } else if (kind === SK.GaleSlash) {
      // Shift 질풍참: 경로를 가르는 비취빛 고속 잔상 터널 링!
      const mat = new THREE.MeshBasicMaterial({ color: 0x74f5e4, transparent: true, opacity: 0.9, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide });
      const cone = new THREE.Mesh(new THREE.CylinderGeometry(0.15, 0.95, 3.2, 12, 1, true), mat);
      cone.position.set(wx, wy, wz);
      cone.rotation.set(Math.PI * 0.5, 0, 0);
      const holder = new THREE.Group();
      holder.position.set(wx, wy, wz);
      holder.rotation.y = -yaw;
      cone.position.set(0, 0, -1.6);
      holder.add(cone);
      addVfx(holder, 0.28, (g, p) => {
        g.scale.set(1 + p * 0.5, 1 + p * 0.5, 1 + p * 1.4);
        mat.opacity = (1 - p) * 0.85;
      });
    } else if (kind === SK.Parry || kind === SK.WindReturn || kind === SK.BoltClash || kind === SK.Shatter) {
      // 패링/역풍반사/가드붕괴: 눈부신 황금·청록 십자 스파크 폭발 + 충격파 링!
      const col = kind === SK.WindReturn ? 0x7ef7e6 : 0xffe47a;
      const grp = new THREE.Group();
      grp.position.set(wx, wy, wz);
      const rMat = new THREE.MeshBasicMaterial({ color: col, transparent: true, opacity: 1.0, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide });
      const ring = new THREE.Mesh(new THREE.RingGeometry(0.18, 0.34, 24), rMat);
      grp.add(ring);
      const flash = new THREE.Mesh(new THREE.OctahedronGeometry(0.32, 0), rMat);
      grp.add(flash);
      addVfx(grp, 0.35, (g, p) => {
        ring.lookAt(this.camera.position);
        const s = 1 + p * 5.2;
        ring.scale.setScalar(s);
        flash.scale.setScalar(Math.max(0.01, 1.4 - p * 1.4));
        rMat.opacity = 1 - p;
      });
    } else if (kind === SK.FireImpact || kind === SK.Airburst || kind === SK.MeteorSlam || kind === SK.BossPulse || kind === SK.UltActivate) {
      // 대형 화염/강습/궁극기 폭발 구체 + 지면 충격파 링!
      const isWind = kind === SK.MeteorSlam;
      const isGold = kind === SK.UltActivate || kind === SK.BossPulse;
      const col = isWind ? 0x74f2e0 : isGold ? 0xffd25e : 0xff6b2e;
      const grp = new THREE.Group();
      grp.position.set(wx, wy, wz);
      const sMat = new THREE.MeshBasicMaterial({ color: col, transparent: true, opacity: 0.88, blending: THREE.AdditiveBlending, depthWrite: false });
      const sphere = new THREE.Mesh(new THREE.SphereGeometry(0.45, 16, 12), sMat);
      grp.add(sphere);
      const rMat = new THREE.MeshBasicMaterial({ color: 0xfff0b5, transparent: true, opacity: 0.95, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide });
      const ring = new THREE.Mesh(new THREE.RingGeometry(0.4, 0.65, 32), rMat);
      ring.rotation.x = -Math.PI * 0.5;
      grp.add(ring);
      const maxScale = (kind === SK.Airburst || kind === SK.BossPulse || kind === SK.UltActivate) ? 8.5 : 5.2;
      addVfx(grp, 0.48, (g, p) => {
        const ease = 1 - (1 - p) * (1 - p);
        sphere.scale.setScalar(1 + ease * maxScale * 0.55);
        ring.scale.setScalar(1 + ease * maxScale);
        sMat.opacity = (1 - p) * 0.85;
        rMat.opacity = (1 - p) * 0.95;
      });
    } else if (kind === SK.Slash || kind === SK.Counter) {
      // 근접 베기 월드 3D 슬래시 아크 (적 또는 플레이어 주변)
      if (actor !== 0) {
        const col = kind === SK.Counter ? 0x8af7e8 : 0xffaa64;
        const mat = new THREE.MeshBasicMaterial({ color: col, transparent: true, opacity: 0.85, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide });
        const mesh = new THREE.Mesh(this.slashGeo, mat);
        mesh.position.set(wx + Math.sin(yaw) * 0.6, wy, wz - Math.cos(yaw) * 0.6);
        mesh.rotation.set(variant === 2 ? -0.35 : 0.25, -yaw + Math.PI * 0.5, 0);
        addVfx(mesh, 0.22, (m, p) => {
          m.scale.setScalar(0.85 + p * 0.45);
          mat.opacity = (1 - p) * 0.85;
        });
      }
    }
  }

  // 시각 2단(음파 잔상) 전용: 소리가 난 '그 자리'에만 확장 파동 링 + 1.05초 고정 스냅샷 잔상!
  spawnEchoWave(ev) {
    const [id, kind, actor, x, y, z, , , , yaw, age] = ev;
    const key = 'e' + id;
    if (this.seenEvents.has(key)) return;
    this.seenEvents.add(key);
    const danger = kind === SK.FireCast || kind === SK.FireImpact || kind === SK.FlameSlash || kind === SK.BossPulse || kind === SK.Slash || kind === SK.DrawBlade || kind === SK.Shot || kind === SK.Burst;
    const col = danger ? 0xff7040 : 0x76f5e0;
    const isFootstep = kind === SK.Metal || kind === SK.Step || kind === SK.Land || kind === SK.Dash;
    const mat = new THREE.MeshBasicMaterial({ color: col, transparent: true, opacity: 0.94, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide });
    const ring = new THREE.Mesh(new THREE.RingGeometry(0.76, 1.0, 36), mat);
    ring.rotation.x = -Math.PI * 0.5;
    ring.position.set(x, Math.max(0.06, y * 0.12), -z);
    this.scene.add(ring);
    const maxScale = isFootstep ? 7.2 : 11.5;
    this.vfxList.push({
      mesh: ring, age, life: isFootstep ? 0.85 : 0.60,
      update: (m, p) => {
        m.scale.setScalar(0.35 + p * maxScale);
        mat.opacity = (1 - p) * (1 - p * 0.35) * 0.94;
      }
    });

    // 적이 낸 위치 노출 소리(발소리·회피·공격·도약 등) → 그 좌표에 고정된 인간형 와이어 잔상 스냅샷 1.05초 유지!
    const reveals = actor !== 0 && (
      kind === SK.Metal || kind === SK.Step || kind === SK.Dash || kind === SK.Land ||
      kind === SK.Jump || kind === SK.WallKick || kind === SK.DrawBlade || kind === SK.Slash ||
      kind === SK.FireCast || kind === SK.Shot || kind === SK.Lift || kind === SK.BossPulse
    );
    if (reveals) {
      const ghost = new THREE.Group();
      ghost.position.set(x, Math.max(0, y - (isFootstep ? 0.06 : 1.15)), -z);
      ghost.rotation.y = -yaw;
      const gMat = new THREE.MeshBasicMaterial({
        color: col, wireframe: true, transparent: true, opacity: 0.78, blending: THREE.AdditiveBlending, depthWrite: false
      });
      const torsoM = new THREE.Mesh(new THREE.CylinderGeometry(0.24, 0.17, 0.72, 8, 2), gMat);
      torsoM.position.y = 1.12;
      const headM = new THREE.Mesh(new THREE.OctahedronGeometry(0.15, 1), gMat);
      headM.position.y = 1.66;
      const legsM = new THREE.Mesh(new THREE.CylinderGeometry(0.18, 0.24, 0.74, 8, 2), gMat);
      legsM.position.y = 0.38;
      ghost.add(torsoM, headM, legsM);
      this.scene.add(ghost);
      this.vfxList.push({
        mesh: ghost, age, life: 1.05,
        update: (g, p) => {
          gMat.opacity = (1 - p) * (1 - p) * 0.78;
          g.position.y += 0.0012;
        }
      });
    }
  }

  // 검 테마 색상 적용
  applyBladeTheme(katana, theme, sightP, ultOn) {
    const themes = [
      { edge: 0xfff8e6, blade: 0xd0e2e8, guard: 0xe6be73, aura: 0xff8442 }, // Steel
      { edge: 0xffe4a8, blade: 0xd95e36, guard: 0xff9e54, aura: 0xff5a26 }, // Ember
      { edge: 0xd8fff5, blade: 0x4cc4b0, guard: 0x7ef2dc, aura: 0x5cf5dc }, // Jade
      { edge: 0xf4c2ff, blade: 0x4a3166, guard: 0xa674f0, aura: 0xc85cff }  // Eclipse
    ];
    const t = themes[theme % 4] || themes[0];
    katana.bladeMat.color.setHex(t.blade);
    katana.guardMat.color.setHex(t.guard);
    if (ultOn) {
      katana.edgeMat.color.setHex(0xfffbe0);
      katana.edgeMat.emissive.setHex(0xffc947);
      katana.edgeMat.emissiveIntensity = 2.8;
      katana.auraMat.color.setHex(0xffc43d);
      katana.auraMat.opacity = 0.65;
    } else if (sightP >= 1) {
      katana.edgeMat.color.setHex(0xfff3c8);
      katana.edgeMat.emissive.setHex(t.aura);
      katana.edgeMat.emissiveIntensity = 0.95 + sightP * 0.72;
      katana.auraMat.color.setHex(t.aura);
      katana.auraMat.opacity = 0.18 + sightP * 0.17;
    } else {
      katana.edgeMat.color.setHex(t.edge);
      katana.edgeMat.emissive.setHex(t.aura);
      katana.edgeMat.emissiveIntensity = 0.22;
      katana.auraMat.opacity = 0.0;
    }
  }

  render(snap) {
    if (!this.ready || !snap || snap.m !== 1) return;
    const t = snap.t || 0;
    const sight = snap.sight || 0;
    const ear = snap.ear || 0;

    // 시각 3단 완전 암전: WebGL 화면을 완전 흑색으로 클리어 (2D 레이더/HP만 또렷하게 표시)
    if (sight === 3) {
      this.renderer.setClearColor(0x000000, 1);
      this.renderer.clear(true, true, true);
      return;
    }

    this.ensureVenue(snap.site);

    // 카메라 동기화 (C# 수평 FOV -> Three.js 수직 FOV + 왼손->오른손 z->-z 완벽 정합!)
    const [cx, cy, cz, yaw, pitch, fovX] = snap.cam;
    const vFov = (2 * Math.atan(Math.tan((fovX * Math.PI) / 360) / this.camera.aspect) * 180) / Math.PI;
    if (Math.abs(this.camera.fov - vFov) > 0.05) {
      this.camera.fov = vFov;
      this.camera.updateProjectionMatrix();
    }
    this.camera.position.set(cx, cy, -cz);
    this.camera.rotation.set(pitch, -yaw, 0);

    // 시각 단계별 GPU 대기 & 에코 비전 연출
    const echoVision = sight === 2;
    if (this.venueGroup) {
      this.venueGroup.visible = !echoVision;
    }
    if (echoVision) {
      this.scene.background = new THREE.Color(0x030709);
      this.scene.fog = new THREE.FogExp2(0x030709, 0.04);
      this.bloomPass.strength = 0.95;
    } else if (sight === 1) {
      this.scene.fog = new THREE.FogExp2(0x161c1f, 0.095);
      this.bloomPass.strength = 0.72;
    } else {
      if (snap.site === 3) this.scene.fog = new THREE.FogExp2(0x472f3b, 0.017);
      else if (snap.site === 4) this.scene.fog = new THREE.FogExp2(0x203038, 0.012);
      else this.scene.fog = new THREE.FogExp2(0x162226, 0.022);
      this.bloomPass.strength = snap.me && snap.me.ul ? 0.78 : 0.50;
    }

    // 화로 불꽃 · 깃발 · 부유 파티클 실시간 애니메이션
    for (const b of this.brazierFlames) {
      const s = 0.88 + 0.24 * Math.sin(t * 14 + b.phase);
      b.flame.scale.set(0.92 + 0.1 * Math.cos(t * 11 + b.phase), s, 0.92);
      b.core.scale.setScalar(0.85 + 0.2 * Math.sin(t * 17 + b.phase));
    }
    for (const bl of this.brazierLights) {
      bl.light.intensity = 2.8 + 0.9 * Math.sin(t * 13 + bl.phase);
    }
    for (const fl of this.flags) {
      fl.mesh.rotation.y = Math.sin(t * 4.2 + fl.phase) * 0.22;
    }
    if (this.motes) {
      this.motes.rotation.y = t * 0.05;
      this.motes.position.y = Math.sin(t * 0.6) * 0.25;
    }

    // 플레이어 화염/궁극기 동적 포인트 라이트
    const me = snap.me;
    if (me && (me.sp >= 1 || me.ul)) {
      this.playerLight.position.set(cx, cy - 0.15, -cz);
      this.playerLight.color.setHex(me.ul ? 0xffcb52 : 0xff7636);
      this.playerLight.intensity = me.ul ? 3.5 : 1.0 + me.sp * 0.75;
    } else {
      this.playerLight.intensity = 0;
    }

    // 적 캐릭터 & 보스 동기화 + 관절 애니메이션
    const activeIds = new Set();
    for (const f of (snap.foes || [])) {
      activeIds.add(f.id);
      let rig = this.foeRigs.get(f.id);
      if (!rig || rig.arch !== f.arch) {
        if (rig) this.scene.remove(rig.root);
        rig = createFighterRig(f.arch, f.col);
        this.foeRigs.set(f.id, rig);
        this.scene.add(rig.root);
      }
      rig.root.position.set(f.x, f.y, -f.z);
      rig.root.rotation.y = -f.yaw;

      if (f.da >= 0) {
        // 쓰러질 때 화려한 분해 축소 연출
        const p = Math.min(1, f.da / 0.70);
        rig.body.scale.setScalar(rig.scale * (1 - p * 0.85));
        rig.body.rotation.x = p * 1.4;
        rig.body.position.y = -p * 0.4;
        rig.tellRingMat.opacity = 0;
        rig.markMat.opacity = 0;
        rig.stunMat.opacity = 0;
        rig.burnMat.opacity = 0;
        continue;
      }

      rig.body.visible = !echoVision || f.mk === 1;
      rig.body.scale.setScalar(rig.scale);
      rig.body.position.y = Math.abs(f.sd) * 0.05 + (f.wg > 0 ? Math.sin(t * 6) * 0.08 : 0);

      // 걷기 / 선딜 / 스윙 / 피격 경직 / 스턴 모션
      const stride = f.sd || 0;
      rig.leftLeg.rotation.x = stride * 0.75;
      rig.rightLeg.rotation.x = -stride * 0.75;
      rig.cape.rotation.x = 0.14 + Math.abs(stride) * 0.35 + Math.sin(t * 5.2 + f.id) * 0.08 + (f.wg > 0 ? 0.35 : 0);

      const recoil = f.ht || 0;
      const stunned = f.st === 1;
      rig.body.rotation.x = stunned ? -0.26 + Math.sin(t * 14) * 0.06 : -recoil * 0.28 + f.sw * 0.16;
      rig.torso.rotation.y = (f.cb === 2 ? -1 : 1) * (f.wd * 0.45 - f.sw * 0.95);

      if (f.gd) {
        rig.rightArm.rotation.set(-1.35, -0.45, -0.55);
        rig.leftArm.rotation.set(-1.15, 0.35, 0.4);
      } else if (stunned) {
        rig.rightArm.rotation.set(-0.3, 0, 0.65);
        rig.leftArm.rotation.set(-0.3, 0, -0.65);
      } else {
        const rev = f.cb === 2 ? -1 : 1;
        rig.rightArm.rotation.set(-0.45 - f.wd * 1.55 + f.sw * 1.95, rev * (f.wd * 0.3 - f.sw * 0.8), 0.18 + f.wd * 0.35);
        rig.leftArm.rotation.set(-0.25 + stride * 0.55 - (f.wp === 4 ? f.wd * 1.4 : 0), 0, -0.15);
      }

      // 보스 날개 퍼덕임 & 광륜 회전
      for (const bw of rig.bossWings) {
        bw.grp.rotation.y = bw.side * (0.22 + 0.28 * Math.sin(t * 8.5 + bw.idx * 0.8));
      }
      if (rig.bossHalo) {
        rig.bossHalo.rotation.z = t * (f.ph > 0 ? 2.4 : 1.0);
      }

      // 피격 백색 플래시!
      for (const m of rig.flashMats) {
        if (recoil > 0.12) {
          m.emissive.setHex(0xffffff);
          m.emissiveIntensity = recoil * 1.6;
        } else if (f.mk) {
          m.emissive.setHex(0xffc947);
          m.emissiveIntensity = 0.42;
        } else {
          m.emissive.setHex(0x000000);
          m.emissiveIntensity = 0;
        }
      }

      // 적 공격 직전 3D 수축 패링 링!
      if (f.sr > 0 && f.sr <= 0.38) {
        const frac = f.sr / 0.38;
        rig.tellRing.lookAt(this.camera.position);
        rig.tellRing.scale.setScalar(0.55 + frac * 1.9);
        rig.tellRingMat.color.setHex(frac < 0.42 ? 0xff4536 : 0xffe478);
        rig.tellRingMat.opacity = 0.92;
      } else {
        rig.tellRingMat.opacity = 0;
      }

      // V 잔향 표식 / 스턴 링 / 화상 오라 / 에코 실루엣(시각 2단에서는 상시 캡슐 숨김! 오직 표식된 적만 황금 투시!)
      rig.markMat.opacity = f.mk ? 0.92 : 0;
      rig.markRing.rotation.z = t * 3.5;
      rig.stunMat.opacity = stunned ? 0.92 : 0;
      rig.stunRing.rotation.z = t * 5.2;
      rig.burnMat.opacity = f.bn ? 0.48 + 0.22 * Math.sin(t * 16) : 0;
      rig.burnAura.rotation.y = t * 4.5;
      rig.echoMat.opacity = (echoVision && f.mk === 1) ? 0.92 : 0;
      rig.echoMat.color.setHex(0xffd666);
    }

    // 사라진 적 제거
    for (const [id, rig] of this.foeRigs.entries()) {
      if (!activeIds.has(id)) {
        this.scene.remove(rig.root);
        this.foeRigs.delete(id);
      }
    }

    // 날아가는 화염탄 / 반사탄 (HDR 발광 구체 + 동적 포인트 라이트)
    const activeFlames = new Set();
    for (const b of (snap.flames || [])) {
      const [id, bx, by, bz, , , , tier, ret] = b;
      activeFlames.add(id);
      let fm = this.flameMeshes.get(id);
      if (!fm) {
        const g = new THREE.Group();
        const r = tier === 3 ? 0.38 : 0.24;
        const cCol = ret ? 0xd4fff8 : 0xfff3b8;
        const oCol = ret ? 0x45e8d8 : 0xff6424;
        const core = new THREE.Mesh(new THREE.IcosahedronGeometry(r * 0.65, 2), new THREE.MeshBasicMaterial({ color: cCol }));
        const shell = new THREE.Mesh(new THREE.IcosahedronGeometry(r, 1), new THREE.MeshBasicMaterial({ color: oCol, transparent: true, opacity: 0.78, blending: THREE.AdditiveBlending }));
        const pt = new THREE.PointLight(oCol, tier === 3 ? 4.5 : 2.8, tier === 3 ? 11 : 7.5);
        g.add(core, shell, pt);
        this.scene.add(g);
        fm = { grp: g, shell };
        this.flameMeshes.set(id, fm);
      }
      fm.grp.position.set(bx, by, -bz);
      fm.shell.rotation.set(t * 9, t * 7, 0);
      fm.shell.scale.setScalar(0.92 + 0.16 * Math.sin(t * 22 + id));
    }
    for (const [id, fm] of this.flameMeshes.entries()) {
      if (!activeFlames.has(id)) {
        this.scene.remove(fm.grp);
        this.flameMeshes.delete(id);
      }
    }

    // 전투 이벤트 VFX 스폰 & 업데이트
    for (const ev of (snap.ev || [])) {
      if (echoVision && ear === 0) this.spawnEchoWave(ev);
      else this.spawnEventVfx(ev);
    }
    const dtApprox = 1 / 60;
    for (let i = this.vfxList.length - 1; i >= 0; i--) {
      const v = this.vfxList[i];
      v.age += dtApprox;
      const p = v.age / v.life;
      if (p >= 1) {
        this.scene.remove(v.mesh);
        this.vfxList.splice(i, 1);
      } else {
        v.update(v.mesh, p);
      }
    }
    if (this.seenEvents.size > 400) this.seenEvents.clear();

    // 메인 3D 월드 HDR Bloom 합성 렌더링!
    this.composer.render();

    // 1인칭 오버워치급 양손 검 + 패링 방어막 + 1인칭 슬래시 아크 오버레이 렌더링
    if (me && me.al && !echoVision) {
      this.updateViewModel(me, snap.theme || 0, t);
      this.renderer.clearDepth();
      this.renderer.render(this.vm.scene, this.vm.camera);
    }
  }

  updateViewModel(me, theme, t) {
    const vm = this.vm;
    const wind = me.wd || 0;
    const swing = me.sw || 0;
    const guard = me.gd || 0;
    const combo = me.cb || 1;
    const bob = me.mv ? Math.sin(me.tp) * 0.015 : Math.sin(t * 2.2) * 0.005;
    const bank = (me.bk || 0) * 0.04;
    const flip = combo === 2 ? -1 : 1;

    this.applyBladeTheme(vm.katana, theme, me.sp || 0, me.ul === 1);

    // 오른손 검 3연격 + 정밀 패링 + 질풍참 역동 포즈
    if (guard > 0.05) {
      // 정밀 패링: 검을 화면 중앙 가로/대각으로 힘차게 세움!
      vm.rightHand.position.set(0.05 - guard * 0.14, -0.14 + guard * 0.08 + bob, -0.54 + guard * 0.06);
      vm.rightHand.rotation.set(0.18, 0.25, 1.18 * guard);
    } else {
      const xPos = 0.32 - bank + flip * (0.14 * wind - 0.56 * swing);
      const yPos = -0.26 + bob + (combo === 3 ? 0.26 * wind - 0.34 * swing : combo === 2 ? -0.10 * wind + 0.18 * swing : 0.14 * wind - 0.08 * swing);
      const zPos = -0.54 - 0.14 * swing + 0.06 * wind - (me.ds || 0) * 0.12;
      vm.rightHand.position.set(xPos, yPos, zPos);
      vm.rightHand.rotation.set(
        -0.42 - 0.45 * wind + (combo === 3 ? 1.55 : 0.95) * swing,
        -0.25 + flip * (-0.55 * wind + 1.45 * swing),
        0.24 + flip * (-0.35 * wind + 0.95 * swing)
      );
    }

    // 정밀 패링 육각 에너지 방어막 (정밀 구간 황금 / 일반 구간 비취!)
    if (guard > 0.05) {
      const col = me.pp ? 0xffe478 : 0x76f5e4;
      vm.parryShieldMat.color.setHex(col);
      vm.parryShieldMat.opacity = 0.18 * guard;
      vm.parryRingMat.color.setHex(col);
      vm.parryRingMat.opacity = 0.85 * guard;
      vm.parryRing.rotation.z = t * 3.8;
      vm.parryShield.rotation.z = -t * 1.4;
      const pulse = 0.96 + 0.06 * Math.sin(t * 24);
      vm.parryShield.scale.setScalar(pulse);
      vm.parryRing.scale.setScalar(pulse);
    } else {
      vm.parryShieldMat.opacity = 0;
      vm.parryRingMat.opacity = 0;
    }

    // 1인칭 3D 초승달 슬래시 아크 (매 검격마다 화면 앞에 쫙 그어짐!)
    if (swing > 0.12 && me.ls !== 4) {
      const sCol = me.ul ? 0xffd566 : me.sp >= 2 ? 0xff7b3c : me.sp === 1 ? 0xffae66 : 0xb2f0e4;
      vm.fpSlashMat.color.setHex(sCol);
      vm.fpSlashMat.opacity = swing * 0.85;
      vm.fpSlash.rotation.set(
        combo === 3 ? 0.18 : 0.08,
        (combo === 2 ? -1 : 1) * (1.2 - swing * 2.1),
        combo === 3 ? Math.PI * 0.46 : combo === 2 ? -0.38 : 0.32
      );
      vm.fpSlash.scale.setScalar(0.85 + (1 - swing) * 0.55);
    } else {
      vm.fpSlashMat.opacity = 0;
    }

    // 왼손: 업화 시전 화염구 또는 청각/질풍참 바람 소용돌이
    const showLeft = me.ca === 1 || me.ep > 0 || me.ds > 0.05 || me.ul === 1;
    vm.leftHand.visible = showLeft;
    if (showLeft) {
      vm.leftHand.position.set(-0.31 - bank * 0.5, -0.25 + bob + (me.ca ? 0.10 : 0.02), -0.48 - (me.ca ? 0.08 : 0));
      vm.leftHand.rotation.set(me.ca ? -0.35 : -0.15, 0.25, -0.15);
      vm.castOrbMat.opacity = me.ca || me.ul ? 0.90 : 0;
      vm.castOrb.rotation.set(t * 7, t * 5, 0);
      vm.castOrb.scale.setScalar(0.85 + 0.25 * Math.sin(t * 18));
      vm.windSwirlMat.opacity = (me.ep > 0 || me.ds > 0.05) ? 0.82 : 0;
      vm.windSwirl.rotation.z = t * 9.5;
    }

    vm.rim.color.setHex(me.ul ? 0xffc947 : me.sp >= 1 ? 0xff7838 : 0x74f2e0);
    vm.rim.intensity = me.ul ? 2.8 : 1.3 + (me.sp || 0) * 0.5;
  }
}
