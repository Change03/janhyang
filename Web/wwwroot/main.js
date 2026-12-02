import { dotnet } from './_framework/dotnet.js';
import { GpuRenderer3D } from './gpu3d.js';

const WORLD_W = 640;
const WORLD_H = 360;
const UI_W = 1200;
const UI_H = 720;

const glCanvas = document.getElementById('gl3d');
const canvas = document.getElementById('game');
const ctx = canvas.getContext('2d', { alpha: true });
const stage = document.getElementById('stage');
const loadingEl = document.getElementById('loading');
const statusEl = document.getElementById('load-status');

// WebGL 2.0 GPU 3D 렌더러 초기화 (PBR · 실시간 그림자 · HDR Bloom)
let gpu3d = null;
let gpuReady = false;
let gpuActiveFrame = false;
try {
  gpu3d = new GpuRenderer3D(glCanvas);
  gpuReady = gpu3d.ready;
} catch (err) {
  console.warn('WebGL 3D 초기화 실패, CPU 폴백 모드로 전환:', err);
  gpuReady = false;
}

// CPU 폴백 & 솔로 전장 미리보기용 오프스크린 캔버스
const worldCanvas = document.createElement('canvas');
worldCanvas.width = WORLD_W;
worldCanvas.height = WORLD_H;
const worldCtx = worldCanvas.getContext('2d', { alpha: false });
const worldImg = worldCtx.createImageData(WORLD_W, WORLD_H);
const worldBytes = new Uint8Array(worldImg.data.buffer);

// 타이틀 키아트 이미지 비동기 로드
const artImg = new Image();
let artReady = false;
artImg.onload = () => { artReady = true; };
artImg.src = 'TitleArt.png';

// Web Audio 24kHz 실시간 스테레오 출력
let audioCtx = null;
let audioReady = false;
let audioBytes = new Uint8Array(1024 * 2 * 4);
let audioFloats = new Float32Array(audioBytes.buffer);
let exportsRef = null;

function ensureAudio() {
  if (audioReady) {
    if (audioCtx && audioCtx.state === 'suspended') audioCtx.resume();
    return;
  }
  const AudioCtor = window.AudioContext || window.webkitAudioContext;
  if (!AudioCtor || !exportsRef) return;
  try {
    audioCtx = new AudioCtor({ sampleRate: 24000 });
  } catch (_) {
    audioCtx = new AudioCtor();
  }
  const bufSize = 1024;
  const node = audioCtx.createScriptProcessor(bufSize, 0, 2);
  const ratio = audioCtx.sampleRate / 24000;
  node.onaudioprocess = (ev) => {
    const outL = ev.outputBuffer.getChannelData(0);
    const outR = ev.outputBuffer.getChannelData(1);
    const outLen = outL.length;
    if (!exportsRef) { outL.fill(0); outR.fill(0); return; }
    const srcFrames = Math.max(64, Math.ceil(outLen / ratio));
    const needed = srcFrames * 2 * 4;
    if (audioBytes.length !== needed) {
      audioBytes = new Uint8Array(needed);
      audioFloats = new Float32Array(audioBytes.buffer);
    }
    exportsRef.GenerateAudio(srcFrames);
    if (Math.abs(ratio - 1) < 0.01) {
      for (let i = 0; i < outLen; i++) {
        outL[i] = audioFloats[i * 2];
        outR[i] = audioFloats[i * 2 + 1];
      }
    } else {
      for (let i = 0; i < outLen; i++) {
        const idx = Math.min(srcFrames - 1, Math.floor(i / ratio));
        outL[i] = audioFloats[idx * 2];
        outR[i] = audioFloats[idx * 2 + 1];
      }
    }
  };
  node.connect(audioCtx.destination);
  audioReady = true;
}

function rgbCss(rgb, alpha = 255) {
  const r = (rgb >> 16) & 255;
  const g = (rgb >> 8) & 255;
  const b = rgb & 255;
  return alpha >= 255 ? `rgb(${r},${g},${b})` : `rgba(${r},${g},${b},${(alpha / 255).toFixed(3)})`;
}

function drawFitted(img, x, y, w, h) {
  const iw = img.width || WORLD_W;
  const ih = img.height || WORLD_H;
  const scale = Math.max(w / iw, h / ih);
  const sw = w / scale;
  const sh = h / scale;
  ctx.drawImage(img, (iw - sw) * 0.5, (ih - sh) * 0.5, sw, sh, x, y, w, h);
}

// 줄바꿈(\n + 단어/문자 폭 자동 래핑) + 수평/수직 정렬 텍스트 렌더링
function drawWrappedText(text, x, y, w, h, size, rgb, bold, align) {
  ctx.font = `${bold ? '700' : '400'} ${size}px "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans KR", sans-serif`;
  ctx.fillStyle = rgbCss(rgb, 255);
  ctx.textBaseline = 'middle';
  ctx.textAlign = align === 1 ? 'center' : align === 2 ? 'right' : 'left';

  const paragraphs = text.split('\n');
  const lines = [];
  const maxW = Math.max(20, w);
  for (const para of paragraphs) {
    if (ctx.measureText(para).width <= maxW) {
      lines.push(para);
      continue;
    }
    let cur = '';
    for (let i = 0; i < para.length; i++) {
      const ch = para[i];
      if (cur && ctx.measureText(cur + ch).width > maxW) {
        lines.push(cur);
        cur = ch === ' ' ? '' : ch;
      } else {
        cur += ch;
      }
    }
    if (cur) lines.push(cur);
  }

  const lineH = size * 1.28;
  const maxLines = Math.max(1, Math.floor(h / lineH));
  if (lines.length > maxLines) {
    lines.length = maxLines;
    let last = lines[maxLines - 1];
    while (last.length > 1 && ctx.measureText(last + '…').width > maxW)
      last = last.slice(0, -1);
    lines[maxLines - 1] = last + '…';
  }

  const totalH = lines.length * lineH;
  const startY = y + (h - totalH) * 0.5 + lineH * 0.5;
  const tx = align === 1 ? x + w * 0.5 : align === 2 ? x + w : x;
  for (let i = 0; i < lines.length; i++) {
    ctx.fillText(lines[i], tx, startY + i * lineH);
  }
}

function flushUi(cmds) {
  if (!cmds) return;
  ctx.clearRect(0, 0, UI_W, UI_H);
  const rows = cmds.split('\n');
  for (let i = 0; i < rows.length; i++) {
    const line = rows[i];
    if (!line) continue;
    const p = line.split('\t');
    const op = p[0];
    if (op === 'F') {
      const x = +p[1], y = +p[2], w = +p[3], h = +p[4], a = +p[6];
      // GPU 3D 활성 전투 프레임에서는 PaintBody의 초기 불투명 전체 배경 클리어(0,0,1200,720,255)를 투명 유지!
      if (gpuActiveFrame && i === 0 && x === 0 && y === 0 && w >= 1200 && h >= 720 && a >= 255) {
        continue;
      }
      ctx.fillStyle = rgbCss(+p[5], a);
      ctx.fillRect(x, y, w, h);
    } else if (op === 'L') {
      ctx.strokeStyle = rgbCss(+p[5], 255);
      ctx.lineWidth = +p[6];
      ctx.lineCap = 'round';
      ctx.beginPath();
      ctx.moveTo(+p[1], +p[2]);
      ctx.lineTo(+p[3], +p[4]);
      ctx.stroke();
    } else if (op === 'T') {
      const raw = p[9].replace(/\\n/g, '\n').replace(/\\\\/g, '\\');
      drawWrappedText(raw, +p[1], +p[2], +p[3], +p[4], +p[5], +p[6], p[7] === '1', +p[8]);
    } else if (op === 'I') {
      const x = +p[1], y = +p[2], w = +p[3], h = +p[4];
      if (gpuActiveFrame && x === 0 && y === 0 && w >= 1200 && h >= 720) {
        // 아래층 WebGL GPU 3D 캔버스가 풀해상도로 렌더링되므로 2D 캔버스를 투명하게 유지
        ctx.clearRect(0, 0, UI_W, UI_H);
      } else {
        ctx.imageSmoothingEnabled = true;
        drawFitted(worldCanvas, x, y, w, h);
      }
    } else if (op === 'A') {
      ctx.imageSmoothingEnabled = true;
      drawFitted(artReady ? artImg : worldCanvas, +p[1], +p[2], +p[3], +p[4]);
    }
  }
}

// 키보드/마우스 상태 및 가상 좌표 변환
const held = new Set();
let pointerLocked = false;
let inGameNow = false;

function toVirtual(ev) {
  const rect = canvas.getBoundingClientRect();
  return {
    x: (ev.clientX - rect.left) * (UI_W / rect.width),
    y: (ev.clientY - rect.top) * (UI_H / rect.height)
  };
}

document.addEventListener('pointerlockchange', () => {
  const wasLocked = pointerLocked;
  pointerLocked = document.pointerLockElement === canvas;
  if (wasLocked && !pointerLocked && exportsRef) {
    exportsRef.OnPauseIfPlaying();
  }
});

canvas.addEventListener('contextmenu', (e) => e.preventDefault());

canvas.addEventListener('mousemove', (e) => {
  if (!exportsRef) return;
  if (pointerLocked && inGameNow) {
    exportsRef.OnAimDelta(e.movementX, e.movementY);
    return;
  }
  const pt = toVirtual(e);
  exportsRef.OnPointer(pt.x, pt.y);
  canvas.style.cursor = exportsRef.IsOverButton(pt.x, pt.y) ? 'pointer' : 'default';
});

canvas.addEventListener('mousedown', (e) => {
  ensureAudio();
  if (!exportsRef) return;
  if (e.button === 2) {
    // 우클릭: 꾹 누르기 무한 방어 없음 → 정밀 패링/튕겨내기 즉발!
    if (inGameNow && pointerLocked) exportsRef.OnGuard();
    return;
  }
  if (e.button === 1 || e.button === 3) {
    e.preventDefault();
    if (inGameNow && pointerLocked) exportsRef.OnDash();
    return;
  }
  if (e.button !== 0) return;

  if (inGameNow) {
    if (!pointerLocked) {
      canvas.requestPointerLock();
    } else {
      exportsRef.OnAttack(true);
    }
  } else {
    const pt = toVirtual(e);
    exportsRef.OnClick(pt.x, pt.y);
    if (exportsRef.IsInGame() && !pointerLocked) {
      try { canvas.requestPointerLock(); } catch (_) {}
    }
  }
});

window.addEventListener('mouseup', (e) => {
  if (e.button === 0 && exportsRef) exportsRef.OnAttack(false);
});

canvas.addEventListener('wheel', (e) => {
  if (!exportsRef || !inGameNow || !pointerLocked || e.deltaY === 0) return;
  e.preventDefault();
  exportsRef.OnAbility(e.ctrlKey || e.altKey ? 1 : 0, e.deltaY > 0);
}, { passive: false });

window.addEventListener('keydown', (e) => {
  ensureAudio();
  if (!exportsRef) return;
  const code = e.code;

  if (code === 'F11') {
    e.preventDefault();
    toggleFullscreen();
    return;
  }

  if (exportsRef.IsEditingText()) {
    if ((e.ctrlKey || e.metaKey) && code === 'KeyA') { e.preventDefault(); exportsRef.OnClearInput(); return; }
    if (code === 'Backspace') { e.preventDefault(); exportsRef.OnBackspace(); return; }
    if (code === 'Enter') { e.preventDefault(); exportsRef.OnEnter(); return; }
    if (!e.ctrlKey && !e.metaKey && e.key.length === 1) { exportsRef.OnAppend(e.key); return; }
    return;
  }

  if (['Space', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Tab'].includes(code) ||
      ((e.ctrlKey || e.altKey) && (code === 'KeyQ' || code === 'KeyE')))
    e.preventDefault();

  if (held.has(code)) return;
  held.add(code);

  if (code === 'Escape') {
    if (!pointerLocked) exportsRef.OnEsc();
    return;
  }
  if (!inGameNow && (code === 'Tab' || code === 'ArrowUp' || code === 'ArrowDown')) {
    exportsRef.OnNavigate(code === 'ArrowUp' || e.shiftKey ? -1 : 1);
    return;
  }
  // 조작 충돌 원천 차단: Shift는 질풍참 전용, 감각 1단계 회복은 Ctrl/Alt+Q·E (또는 휠 / R 전체 회복) 전용!
  if (code === 'Enter') exportsRef.OnEnter();
  else if (code === 'KeyQ') exportsRef.OnAbility(0, e.ctrlKey || e.altKey);
  else if (code === 'KeyE') exportsRef.OnAbility(1, e.ctrlKey || e.altKey);
  else if (code === 'KeyR') exportsRef.OnRestore();
  else if (code === 'Digit1' || code === 'Numpad1') exportsRef.OnWeapon(0);
  else if (code === 'Digit2' || code === 'Numpad2') exportsRef.OnWeapon(1);
  else if (code === 'Digit3' || code === 'Numpad3') exportsRef.OnWeapon(2);
  else if (code === 'ShiftLeft' || code === 'ShiftRight' || code === 'KeyF') exportsRef.OnDash();
  else if (code === 'KeyZ' || code === 'KeyG') exportsRef.OnUltimate();
  else if (code === 'Space') exportsRef.OnJump();
  else if (code === 'KeyV') exportsRef.OnEchoPulse();
  else if (code === 'KeyT') exportsRef.OnCollect();
  else if (code === 'KeyH') exportsRef.OnMend();
  else if (code === 'KeyB') exportsRef.OnUseSupply();
  else if (code === 'KeyC') exportsRef.OnCastFlame();
  else if (code === 'KeyX') exportsRef.OnTakeFlight();
});

window.addEventListener('keyup', (e) => { held.delete(e.code); });
window.addEventListener('blur', () => {
  held.clear();
  if (exportsRef) exportsRef.OnPauseIfPlaying();
});

function toggleFullscreen() {
  if (!document.fullscreenElement) stage.requestFullscreen().catch(() => {});
  else document.exitFullscreen().catch(() => {});
}
document.getElementById('btn-fullscreen').addEventListener('click', toggleFullscreen);

async function boot() {
  try {
    statusEl.textContent = 'WebAssembly 엔진 & GPU PBR 셰이더 초기화 중…';
    const { setModuleImports, getAssemblyExports, getConfig } = await dotnet
      .withDiagnosticTracing(false)
      .create();

    setModuleImports('main.js', {
      uploadFrame: (view) => {
        view.copyTo(worldBytes);
        worldCtx.putImageData(worldImg, 0, 0);
      },
      flushUi,
      initVenues: (venuesJson) => {
        if (gpuReady && gpu3d) {
          try { gpu3d.setVenues(JSON.parse(venuesJson)); } catch (e) { console.error(e); }
        }
      },
      renderGpu3D: (frameJson) => {
        if (!gpuReady || !gpu3d) { gpuActiveFrame = false; return; }
        try {
          const snap = JSON.parse(frameJson);
          if (snap.m === 1) {
            gpuActiveFrame = true;
            gpu3d.render(snap);
          } else {
            gpuActiveFrame = false;
          }
        } catch (e) {
          console.error('GPU 렌더 오류:', e);
        }
      },
      pushAudio: (view) => {
        view.copyTo(audioBytes);
      },
      saveStorage: (k, v) => {
        try { localStorage.setItem(k, v); } catch (_) {}
      },
      loadStorage: (k) => {
        try { return localStorage.getItem(k) || ''; } catch (_) { return ''; }
      },
      copyClipboard: (t) => {
        try { navigator.clipboard.writeText(t); } catch (_) {}
      }
    });

    const config = getConfig();
    const asmExports = await getAssemblyExports(config.mainAssemblyName);
    exportsRef = asmExports.Janhyang.Web.WebBridge;
    exportsRef.SetGpuMode(gpuReady);
    exportsRef.Init();

    loadingEl.style.display = 'none';

    let lastTs = performance.now();
    function loop(now) {
      const dt = Math.min(0.08, Math.max(0.001, (now - lastTs) / 1000));
      lastTs = now;

      const fwd = (held.has('KeyW') ? 1 : 0) - (held.has('KeyS') ? 1 : 0);
      const side = (held.has('KeyD') ? 1 : 0) - (held.has('KeyA') ? 1 : 0);
      const quiet = held.has('ControlLeft') || held.has('ControlRight');
      const mapHeld = held.has('KeyM');
      const arrowYaw = (held.has('ArrowRight') ? 1 : 0) - (held.has('ArrowLeft') ? 1 : 0);
      const arrowPitch = (held.has('ArrowUp') ? 1 : 0) - (held.has('ArrowDown') ? 1 : 0);

      const wasInGame = inGameNow;
      inGameNow = exportsRef.StepFrame(dt, fwd, side, quiet, false, mapHeld, arrowYaw, arrowPitch);
      if (wasInGame && !inGameNow && pointerLocked) {
        try { document.exitPointerLock(); } catch (_) {}
      }
      requestAnimationFrame(loop);
    }
    requestAnimationFrame(loop);
  } catch (err) {
    console.error(err);
    statusEl.textContent = '로딩 오류: ' + (err && err.message ? err.message : String(err));
  }
}

boot();
