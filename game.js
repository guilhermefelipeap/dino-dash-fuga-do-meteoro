(() => {
  'use strict';

  // --- DOM Elements ---
  const canvas = document.getElementById('game-canvas');
  const ctx = canvas.getContext('2d');

  const hudTop = document.getElementById('hud-top');
  const touchControls = document.getElementById('touch-controls');
  const hudScore = document.getElementById('hud-score');
  const hudDistance = document.getElementById('hud-distance');
  const hudAmber = document.getElementById('hud-amber');
  const hudCombo = document.getElementById('hud-combo');
  const hudBiome = document.getElementById('hud-biome');
  const hudPowerups = document.getElementById('hud-powerups');

  const btnMute = document.getElementById('btn-mute');
  const btnPause = document.getElementById('btn-pause');
  const btnJump = document.getElementById('btn-jump');
  const btnSlide = document.getElementById('btn-slide');
  const btnDash = document.getElementById('btn-dash');
  const dashFill = document.getElementById('dash-fill');
  const dashLabel = document.getElementById('dash-label');

  const screenMenu = document.getElementById('screen-menu');
  const screenPause = document.getElementById('screen-pause');
  const screenGameOver = document.getElementById('screen-gameover');

  const menuBestScore = document.getElementById('menu-best-score');
  const menuTotalAmber = document.getElementById('menu-total-amber');
  const dinoCards = Array.from(document.querySelectorAll('.dino-card'));

  const btnStart = document.getElementById('btn-start');
  const btnResume = document.getElementById('btn-resume');
  const btnPauseRestart = document.getElementById('btn-pause-restart');
  const btnPauseMenu = document.getElementById('btn-pause-menu');
  const btnRetry = document.getElementById('btn-retry');
  const btnGoMenu = document.getElementById('btn-go-menu');

  const newRecordBadge = document.getElementById('new-record-badge');
  const goReason = document.getElementById('gameover-reason');
  const goScore = document.getElementById('go-score');
  const goDistance = document.getElementById('go-distance');
  const goAmber = document.getElementById('go-amber');
  const goSmashed = document.getElementById('go-smashed');

  // --- Persistence ---
  const STORAGE_KEY = 'dino_dash_extinction_v1';
  const loadSave = () => {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (raw) return JSON.parse(raw);
    } catch (_) {}
    return { bestScore: 0, totalAmber: 0, selectedDino: 'rex', muted: false };
  };
  const saveData = loadSave();
  const persistSave = () => {
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(saveData));
    } catch (_) {}
  };

  // --- Web Audio Synthesizer (Zero External Assets) ---
  class SoundFX {
    constructor() {
      this.ctx = null;
      this.muted = Boolean(saveData.muted);
    }

    unlock() {
      if (!this.ctx) {
        const AudioCtx = window.AudioContext || window.webkitAudioContext;
        if (AudioCtx) this.ctx = new AudioCtx();
      }
      if (this.ctx && this.ctx.state === 'suspended') {
        this.ctx.resume().catch(() => {});
      }
    }

    toggleMute() {
      this.muted = !this.muted;
      saveData.muted = this.muted;
      persistSave();
      return this.muted;
    }

    tone({ freq = 440, endFreq = null, type = 'sine', duration = 0.12, gain = 0.14, delay = 0 }) {
      if (this.muted || !this.ctx) return;
      const now = this.ctx.currentTime + delay;
      const osc = this.ctx.createOscillator();
      const vol = this.ctx.createGain();
      osc.type = type;
      osc.frequency.setValueAtTime(freq, now);
      if (endFreq !== null) {
        osc.frequency.exponentialRampToValueAtTime(Math.max(30, endFreq), now + duration);
      }
      vol.gain.setValueAtTime(gain, now);
      vol.gain.exponentialRampToValueAtTime(0.001, now + duration);
      osc.connect(vol);
      vol.connect(this.ctx.destination);
      osc.start(now);
      osc.stop(now + duration + 0.01);
    }

    jump(isDouble = false) {
      this.tone({
        freq: isDouble ? 390 : 250,
        endFreq: isDouble ? 760 : 520,
        type: 'triangle',
        duration: 0.13,
        gain: 0.14,
      });
    }

    slide() {
      this.tone({ freq: 220, endFreq: 95, type: 'sawtooth', duration: 0.09, gain: 0.07 });
    }

    amber(combo = 1) {
      const base = 520 + Math.min(combo, 12) * 35;
      this.tone({ freq: base, endFreq: base * 1.25, type: 'sine', duration: 0.09, gain: 0.11 });
    }

    egg() {
      this.tone({ freq: 523, endFreq: 659, type: 'triangle', duration: 0.1, gain: 0.14, delay: 0 });
      this.tone({ freq: 659, endFreq: 880, type: 'triangle', duration: 0.14, gain: 0.14, delay: 0.08 });
    }

    powerup() {
      this.tone({ freq: 400, endFreq: 800, type: 'sine', duration: 0.12, gain: 0.13, delay: 0 });
      this.tone({ freq: 600, endFreq: 1200, type: 'triangle', duration: 0.18, gain: 0.13, delay: 0.09 });
    }

    dash() {
      this.tone({ freq: 180, endFreq: 65, type: 'sawtooth', duration: 0.28, gain: 0.18 });
      this.tone({ freq: 340, endFreq: 120, type: 'square', duration: 0.18, gain: 0.09, delay: 0.03 });
    }

    smash() {
      this.tone({ freq: 140, endFreq: 48, type: 'square', duration: 0.14, gain: 0.16 });
    }

    shieldBreak() {
      this.tone({ freq: 640, endFreq: 180, type: 'sawtooth', duration: 0.22, gain: 0.15 });
    }

    gameover() {
      this.tone({ freq: 280, endFreq: 90, type: 'sawtooth', duration: 0.35, gain: 0.16 });
      this.tone({ freq: 170, endFreq: 55, type: 'triangle', duration: 0.4, gain: 0.16, delay: 0.14 });
    }
  }

  const sfx = new SoundFX();

  // --- Dinosaur Roster ---
  const DINOS = {
    rex: {
      id: 'rex',
      name: 'Rexy',
      bodyColor: '#2ec97a',
      bellyColor: '#a8f0c6',
      accentColor: '#167a48',
      speedMult: 1.0,
      jumpMult: 1.0,
      furyGainMult: 1.0,
      dashDuration: 1.45,
      smashBonus: 80,
      startsWithShield: false,
      regenShieldOnBiome: false,
    },
    velo: {
      id: 'velo',
      name: 'Velo',
      bodyColor: '#2fb8e6',
      bellyColor: '#b7ecff',
      accentColor: '#12638a',
      speedMult: 1.08,
      jumpMult: 1.08,
      furyGainMult: 1.32,
      dashDuration: 1.15,
      smashBonus: 50,
      startsWithShield: false,
      regenShieldOnBiome: false,
    },
    trike: {
      id: 'trike',
      name: 'Trike',
      bodyColor: '#f28729',
      bellyColor: '#ffd9a8',
      accentColor: '#9e4309',
      speedMult: 0.97,
      jumpMult: 0.96,
      furyGainMult: 1.0,
      dashDuration: 1.2,
      smashBonus: 60,
      startsWithShield: true,
      regenShieldOnBiome: true,
    },
  };

  // --- Biomes ---
  const BIOMES = [
    {
      name: 'Selva Jurássica',
      skyTop: [22, 48, 66],
      skyBottom: [242, 174, 92],
      farHill: [31, 78, 74],
      midHill: [22, 58, 52],
      groundTop: [62, 138, 72],
      groundBody: [48, 36, 30],
      meteorGlow: 'rgba(255, 196, 84, 0.7)',
    },
    {
      name: 'Cânion Vermelho',
      skyTop: [62, 24, 52],
      skyBottom: [255, 122, 56],
      farHill: [122, 48, 42],
      midHill: [86, 32, 30],
      groundTop: [194, 92, 48],
      groundBody: [72, 30, 24],
      meteorGlow: 'rgba(255, 138, 48, 0.8)',
    },
    {
      name: 'Caldeira Vulcânica',
      skyTop: [26, 10, 22],
      skyBottom: [178, 34, 34],
      farHill: [58, 18, 28],
      midHill: [38, 14, 22],
      groundTop: [108, 34, 34],
      groundBody: [28, 14, 18],
      meteorGlow: 'rgba(255, 82, 40, 0.92)',
    },
  ];

  const lerp = (a, b, t) => a + (b - a) * t;
  const lerpColor = (c1, c2, t) =>
    `rgb(${Math.round(lerp(c1[0], c2[0], t))}, ${Math.round(lerp(c1[1], c2[1], t))}, ${Math.round(lerp(c1[2], c2[2], t))})`;

  // --- Canvas Sizing ---
  let viewW = 420;
  let viewH = 740;
  let groundY = 580;

  function resizeCanvas() {
    const rect = canvas.parentElement.getBoundingClientRect();
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    viewW = Math.max(320, Math.round(rect.width));
    viewH = Math.max(480, Math.round(rect.height));
    canvas.width = Math.round(viewW * dpr);
    canvas.height = Math.round(viewH * dpr);
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    groundY = Math.round(viewH * 0.78);
  }

  window.addEventListener('resize', resizeCanvas);
  resizeCanvas();

  // --- Game State ---
  let state = 'menu'; // 'menu' | 'playing' | 'paused' | 'gameover'
  let selectedDinoId = DINOS[saveData.selectedDino] ? saveData.selectedDino : 'rex';

  let worldSpeed = 320;
  let distance = 0;
  let score = 0;
  let runAmber = 0;
  let smashedCount = 0;
  let combo = 0;
  let comboTimer = 0;
  let currentBiomeIdx = 0;
  let biomeBlend = 0;
  let prevBiomeIdx = 0;
  let elapsedTime = 0;
  let shakeTime = 0;
  let shakeMag = 0;

  // Spawners
  let obstacleTimer = 1.2;
  let collectibleTimer = 0.8;
  let powerupTimer = 9.5;
  let meteorTimer = 7.0;

  // Entities
  let obstacles = [];
  let collectibles = [];
  let powerups = [];
  let particles = [];
  let floaters = [];
  let bgMeteors = [];

  // Player
  const player = {
    x: 84,
    y: 0,
    vy: 0,
    baseW: 52,
    baseH: 58,
    w: 52,
    h: 58,
    onGround: true,
    jumpsLeft: 2,
    coyoteTimer: 0,
    jumpBuffer: 0,
    sliding: false,
    slideTimer: 0,
    fury: 0, // 0..100
    dashTimer: 0,
    shield: false,
    magnetTimer: 0,
    frenzyTimer: 0,
    invulnTimer: 0,
    runCycle: 0,
    squashX: 1,
    squashY: 1,
  };

  function getDino() {
    return DINOS[selectedDinoId];
  }

  function resetRun() {
    const dino = getDino();
    distance = 0;
    score = 0;
    runAmber = 0;
    smashedCount = 0;
    combo = 0;
    comboTimer = 0;
    currentBiomeIdx = 0;
    prevBiomeIdx = 0;
    biomeBlend = 1;
    elapsedTime = 0;
    shakeTime = 0;
    worldSpeed = 320 * dino.speedMult;

    obstacleTimer = 1.1;
    collectibleTimer = 0.6;
    powerupTimer = 8.0;
    meteorTimer = 6.5;

    obstacles = [];
    collectibles = [];
    powerups = [];
    particles = [];
    floaters = [];

    player.x = Math.round(viewW * 0.21);
    player.w = player.baseW;
    player.h = player.baseH;
    player.y = groundY - player.h;
    player.vy = 0;
    player.onGround = true;
    player.jumpsLeft = 2;
    player.coyoteTimer = 0;
    player.jumpBuffer = 0;
    player.sliding = false;
    player.slideTimer = 0;
    player.fury = 25; // Start with a taste of fury
    player.dashTimer = 0;
    player.shield = dino.startsWithShield;
    player.magnetTimer = 0;
    player.frenzyTimer = 0;
    player.invulnTimer = 0;
    player.runCycle = 0;
    player.squashX = 1;
    player.squashY = 1;

    updateHUD();
  }

  // --- Particle & Floating Text Helpers ---
  function spawnParticles(x, y, color, count = 10, speed = 160) {
    for (let i = 0; i < count; i++) {
      const angle = Math.random() * Math.PI * 2;
      const spd = (0.35 + Math.random() * 0.85) * speed;
      particles.push({
        x,
        y,
        vx: Math.cos(angle) * spd,
        vy: Math.sin(angle) * spd - 40,
        size: 3 + Math.random() * 4.5,
        color,
        life: 0.35 + Math.random() * 0.35,
        maxLife: 0.7,
      });
    }
  }

  function addFloater(x, y, text, color = '#ffe066') {
    floaters.push({ x, y, text, color, life: 0.9, maxLife: 0.9 });
  }

  function triggerShake(magnitude = 7, duration = 0.2) {
    shakeMag = Math.max(shakeMag, magnitude);
    shakeTime = Math.max(shakeTime, duration);
  }

  // --- Player Actions ---
  function requestJump() {
    if (state !== 'playing') return;
    sfx.unlock();
    player.jumpBuffer = 0.12;
    tryConsumeJump();
  }

  function tryConsumeJump() {
    const dino = getDino();
    const canGroundJump = player.onGround || player.coyoteTimer > 0;
    if (canGroundJump) {
      player.sliding = false;
      player.slideTimer = 0;
      player.h = player.baseH;
      player.vy = -640 * dino.jumpMult;
      player.onGround = false;
      player.coyoteTimer = 0;
      player.jumpsLeft = 1;
      player.jumpBuffer = 0;
      player.squashX = 0.82;
      player.squashY = 1.2;
      sfx.jump(false);
      spawnParticles(player.x + player.w * 0.4, groundY - 4, '#f5d9a8', 7, 110);
      return true;
    }
    if (player.jumpsLeft > 0) {
      player.sliding = false;
      player.slideTimer = 0;
      player.h = player.baseH;
      player.vy = -575 * dino.jumpMult;
      player.jumpsLeft = 0;
      player.jumpBuffer = 0;
      player.squashX = 0.84;
      player.squashY = 1.18;
      sfx.jump(true);
      spawnParticles(player.x + player.w * 0.5, player.y + player.h, '#fff4cc', 9, 130);
      return true;
    }
    return false;
  }

  function startSlideOrFastFall(holdDuration = 0.52) {
    if (state !== 'playing') return;
    sfx.unlock();
    if (!player.onGround) {
      // Fast-fall slam!
      player.vy = Math.max(player.vy, 980);
      player.sliding = true;
      player.slideTimer = 0.35;
      sfx.slide();
      return;
    }
    if (!player.sliding) {
      player.sliding = true;
      player.h = Math.round(player.baseH * 0.54);
      player.y = groundY - player.h;
      player.squashX = 1.24;
      player.squashY = 0.78;
      sfx.slide();
      spawnParticles(player.x + player.w * 0.3, groundY - 3, '#e8cfa0', 5, 90);
    }
    player.slideTimer = Math.max(player.slideTimer, holdDuration);
  }

  function activateDash() {
    if (state !== 'playing') return;
    if (player.fury < 100 || player.dashTimer > 0) return;
    sfx.unlock();
    const dino = getDino();
    player.fury = 0;
    player.dashTimer = dino.dashDuration;
    player.invulnTimer = Math.max(player.invulnTimer, dino.dashDuration + 0.2);
    triggerShake(6, 0.22);
    sfx.dash();
    addFloater(player.x + 20, player.y - 14, 'INVESTIDA!', '#ffae00');
    spawnParticles(player.x + player.w * 0.5, player.y + player.h * 0.5, '#ff8800', 18, 220);
  }

  // --- Spawning Logic ---
  function spawnObstacle() {
    const roll = Math.random();
    const biomeTier = currentBiomeIdx;
    const spawnX = viewW + 60;

    if (roll < 0.34) {
      // Fallen log / thorn bush (low)
      obstacles.push({
        type: 'log',
        x: spawnX,
        y: groundY - 38,
        w: 44,
        h: 38,
        destructible: true,
      });
    } else if (roll < 0.64) {
      // Tall rock / volcanic pillar
      const h = biomeTier >= 1 ? 74 : 62;
      obstacles.push({
        type: 'rock',
        x: spawnX,
        y: groundY - h,
        w: 46,
        h,
        destructible: true,
      });
    } else if (roll < 0.9 || biomeTier === 0) {
      // Pterodactyl (mid altitude -> slide under or jump over)
      const high = Math.random() < 0.62;
      const y = high ? groundY - 82 : groundY - 46;
      obstacles.push({
        type: 'ptero',
        x: spawnX,
        y,
        w: 54,
        h: 32,
        wingPhase: Math.random() * Math.PI * 2,
        speedExtra: 55 + biomeTier * 20,
        destructible: true,
      });
    } else {
      // Diagonal falling meteor fragment (Volcanic / Canyon)
      obstacles.push({
        type: 'meteor',
        x: viewW * (0.58 + Math.random() * 0.38),
        y: -48,
        w: 36,
        h: 36,
        vx: -(worldSpeed * 0.55 + 90),
        vy: 330 + biomeTier * 35,
        warnTimer: 0.45,
        destructible: true,
      });
    }
  }

  function spawnCollectiblePattern() {
    const baseX = viewW + 40;
    const pattern = Math.random();

    if (pattern < 0.45) {
      // Jump arc of 5 ambers
      for (let i = 0; i < 5; i++) {
        const t = i / 4;
        const arcH = Math.sin(t * Math.PI) * 95;
        collectibles.push({
          type: 'amber',
          x: baseX + i * 36,
          y: groundY - 32 - arcH,
          r: 11,
          bob: i * 0.5,
        });
      }
    } else if (pattern < 0.82) {
      // Low line of 4 ambers (great for sliding)
      for (let i = 0; i < 4; i++) {
        collectibles.push({
          type: 'amber',
          x: baseX + i * 34,
          y: groundY - 24,
          r: 11,
          bob: i * 0.4,
        });
      }
    } else {
      // Rare golden egg high in the air
      collectibles.push({
        type: 'egg',
        x: baseX + 20,
        y: groundY - 118,
        r: 15,
        bob: 0,
      });
    }
  }

  function spawnPowerup() {
    const types = ['magnet', 'shield', 'frenzy'];
    const type = types[Math.floor(Math.random() * types.length)];
    powerups.push({
      type,
      x: viewW + 50,
      y: groundY - 88 - Math.random() * 45,
      r: 18,
      bob: Math.random() * Math.PI * 2,
    });
  }

  // --- Collision Helper (Forgiving Hitboxes) ---
  function rectsOverlap(a, b) {
    return a.x < b.x + b.w && a.x + a.w > b.x && a.y < b.y + b.h && a.y + a.h > b.y;
  }

  function getPlayerHitbox() {
    return {
      x: player.x + 8,
      y: player.y + 6,
      w: player.w - 16,
      h: player.h - 10,
    };
  }

  // --- Update Loop ---
  function update(dt) {
    elapsedTime += dt;

    // Background ambient meteors even in menu
    if (Math.random() < dt * (currentBiomeIdx === 2 ? 2.4 : 0.7)) {
      bgMeteors.push({
        x: Math.random() * viewW * 1.2 + viewW * 0.2,
        y: -20,
        vx: -(180 + Math.random() * 140),
        vy: 140 + Math.random() * 110,
        len: 30 + Math.random() * 45,
        life: 1.4,
      });
    }
    for (let i = bgMeteors.length - 1; i >= 0; i--) {
      const m = bgMeteors[i];
      m.x += m.vx * dt;
      m.y += m.vy * dt;
      m.life -= dt;
      if (m.life <= 0 || m.y > groundY) bgMeteors.splice(i, 1);
    }

    if (state !== 'playing') return;

    const dino = getDino();

    // Speed progression
    const targetBaseSpeed = Math.min(620, (320 + distance * 0.16) * dino.speedMult);
    const boostMult = player.frenzyTimer > 0 ? 1.42 : player.dashTimer > 0 ? 1.55 : 1.0;
    worldSpeed = lerp(worldSpeed, targetBaseSpeed * boostMult, dt * 4.5);

    // Distance & passive score
    const deltaDist = (worldSpeed * dt) / 26;
    distance += deltaDist;
    score += deltaDist * (player.frenzyTimer > 0 ? 3 : 1.5);

    // Passive fury regeneration
    if (player.dashTimer <= 0 && player.fury < 100) {
      player.fury = Math.min(100, player.fury + dt * 4.5 * dino.furyGainMult);
    }

    // Biome progression every 400m
    const nextBiome = Math.floor(distance / 400) % BIOMES.length;
    if (nextBiome !== currentBiomeIdx) {
      prevBiomeIdx = currentBiomeIdx;
      currentBiomeIdx = nextBiome;
      biomeBlend = 0;
      addFloater(viewW * 0.5, viewH * 0.32, BIOMES[currentBiomeIdx].name.toUpperCase(), '#ffd166');
      if (dino.regenShieldOnBiome && !player.shield) {
        player.shield = true;
        addFloater(player.x + 20, player.y - 24, 'ESCUDO REGENERADO!', '#38bdf8');
        sfx.powerup();
      }
    }
    if (biomeBlend < 1) {
      biomeBlend = Math.min(1, biomeBlend + dt * 0.55);
    }

    // Timers
    if (comboTimer > 0) {
      comboTimer -= dt;
      if (comboTimer <= 0) combo = 0;
    }
    if (player.dashTimer > 0) {
      player.dashTimer -= dt;
      if (Math.random() < 0.7) {
        spawnParticles(player.x, player.y + player.h * 0.5, '#ff8c1a', 1, 80);
      }
    }
    if (player.magnetTimer > 0) player.magnetTimer -= dt;
    if (player.frenzyTimer > 0) {
      player.frenzyTimer -= dt;
      if (Math.random() < 0.6) {
        spawnParticles(player.x + 10, player.y + player.h * 0.4, '#ff4757', 1, 95);
      }
    }
    if (player.invulnTimer > 0) player.invulnTimer -= dt;
    if (shakeTime > 0) {
      shakeTime -= dt;
      if (shakeTime <= 0) shakeMag = 0;
    }

    // Player physics
    if (player.onGround) {
      player.coyoteTimer = 0.09;
    } else if (player.coyoteTimer > 0) {
      player.coyoteTimer -= dt;
    }

    if (player.jumpBuffer > 0) {
      player.jumpBuffer -= dt;
      tryConsumeJump();
    }

    if (player.sliding) {
      player.slideTimer -= dt;
      if (player.slideTimer <= 0 && !slideHeld) {
        player.sliding = false;
        player.h = player.baseH;
        if (player.onGround) player.y = groundY - player.h;
      }
    }

    const gravity = 1950;
    player.vy += gravity * dt;
    player.y += player.vy * dt;

    if (player.y + player.h >= groundY) {
      if (!player.onGround && player.vy > 220) {
        player.squashX = 1.18;
        player.squashY = 0.84;
        spawnParticles(player.x + player.w * 0.4, groundY - 2, '#d8be92', 6, 95);
      }
      player.y = groundY - player.h;
      player.vy = 0;
      player.onGround = true;
      player.jumpsLeft = 2;
    } else {
      player.onGround = false;
    }

    player.squashX = lerp(player.squashX, 1, dt * 12);
    player.squashY = lerp(player.squashY, 1, dt * 12);
    player.runCycle += dt * (worldSpeed * 0.042);

    // Spawn obstacles
    obstacleTimer -= dt;
    if (obstacleTimer <= 0) {
      spawnObstacle();
      const minGap = Math.max(0.68, 1.38 - distance * 0.00035);
      obstacleTimer = minGap + Math.random() * 0.65;
    }

    // Spawn collectibles
    collectibleTimer -= dt;
    if (collectibleTimer <= 0) {
      spawnCollectiblePattern();
      collectibleTimer = 1.55 + Math.random() * 1.1;
    }

    // Spawn powerups
    powerupTimer -= dt;
    if (powerupTimer <= 0) {
      spawnPowerup();
      powerupTimer = 13 + Math.random() * 7;
    }

    // Update obstacles
    const pBox = getPlayerHitbox();
    const smashing = player.dashTimer > 0 || player.frenzyTimer > 0;

    for (let i = obstacles.length - 1; i >= 0; i--) {
      const o = obstacles[i];
      if (o.type === 'meteor') {
        if (o.warnTimer > 0) {
          o.warnTimer -= dt;
        } else {
          o.x += o.vx * dt;
          o.y += o.vy * dt;
          if (Math.random() < 0.6) {
            spawnParticles(o.x + o.w * 0.5, o.y + o.h * 0.5, '#ff6b2b', 1, 70);
          }
          if (o.y + o.h >= groundY) {
            spawnParticles(o.x + o.w * 0.5, groundY - 4, '#ff5400', 12, 180);
            triggerShake(4, 0.12);
            obstacles.splice(i, 1);
            continue;
          }
        }
      } else {
        const extra = o.speedExtra || 0;
        o.x -= (worldSpeed + extra) * dt;
        if (o.type === 'ptero') o.wingPhase += dt * 13;
      }

      if (o.x + o.w < -60) {
        obstacles.splice(i, 1);
        continue;
      }

      const oBox = { x: o.x + 5, y: o.y + 5, w: o.w - 10, h: o.h - 10 };
      if (rectsOverlap(pBox, oBox)) {
        if (smashing) {
          const bonus = dino.smashBonus;
          score += bonus;
          smashedCount += 1;
          sfx.smash();
          triggerShake(6, 0.14);
          spawnParticles(o.x + o.w * 0.5, o.y + o.h * 0.5, '#ffae42', 16, 220);
          addFloater(o.x, o.y - 10, `SMASH +${bonus}`, '#ffb800');
          obstacles.splice(i, 1);
        } else if (player.invulnTimer > 0) {
          // Grace frames after shield break
        } else if (player.shield) {
          player.shield = false;
          player.invulnTimer = 1.0;
          sfx.shieldBreak();
          triggerShake(8, 0.22);
          spawnParticles(player.x + player.w * 0.5, player.y + player.h * 0.5, '#38bdf8', 18, 220);
          addFloater(player.x, player.y - 16, 'ESCUDO SALVOU!', '#7dd3fc');
          obstacles.splice(i, 1);
        } else {
          handleGameOver(o.type);
          return;
        }
      }
    }

    // Update collectibles
    for (let i = collectibles.length - 1; i >= 0; i--) {
      const c = collectibles[i];
      c.x -= worldSpeed * dt;
      c.bob += dt * 6;

      if (player.magnetTimer > 0) {
        const dx = player.x + player.w * 0.5 - c.x;
        const dy = player.y + player.h * 0.5 - c.y;
        const dist = Math.hypot(dx, dy);
        if (dist < 220 && dist > 1) {
          c.x += (dx / dist) * 520 * dt;
          c.y += (dy / dist) * 520 * dt;
        }
      }

      if (c.x < -40) {
        collectibles.splice(i, 1);
        continue;
      }

      const cBox = { x: c.x - c.r, y: c.y - c.r, w: c.r * 2, h: c.r * 2 };
      if (rectsOverlap(pBox, cBox)) {
        combo = Math.min(15, combo + 1);
        comboTimer = 2.4;
        if (c.type === 'egg') {
          runAmber += 5;
          score += 150;
          player.fury = Math.min(100, player.fury + 24 * dino.furyGainMult);
          sfx.egg();
          spawnParticles(c.x, c.y, '#fff3b0', 14, 170);
          addFloater(c.x, c.y - 10, 'OVO RARO +150', '#ffe066');
        } else {
          runAmber += 1;
          const pts = 15 + combo * 3;
          score += pts;
          player.fury = Math.min(100, player.fury + 7.5 * dino.furyGainMult);
          sfx.amber(combo);
          spawnParticles(c.x, c.y, '#ffb800', 6, 120);
          if (combo >= 5 && combo % 5 === 0) {
            addFloater(c.x, c.y - 12, `COMBO x${combo}!`, '#ffd166');
          }
        }
        collectibles.splice(i, 1);
      }
    }

    // Update powerups
    for (let i = powerups.length - 1; i >= 0; i--) {
      const p = powerups[i];
      p.x -= worldSpeed * dt;
      p.bob += dt * 5;
      if (p.x < -50) {
        powerups.splice(i, 1);
        continue;
      }
      const puBox = { x: p.x - p.r, y: p.y - p.r, w: p.r * 2, h: p.r * 2 };
      if (rectsOverlap(pBox, puBox)) {
        sfx.powerup();
        if (p.type === 'magnet') {
          player.magnetTimer = 7.5;
          addFloater(p.x, p.y - 12, 'ÍMÃ DE ÂMBAR!', '#c084fc');
          spawnParticles(p.x, p.y, '#c084fc', 14, 170);
        } else if (p.type === 'shield') {
          player.shield = true;
          addFloater(p.x, p.y - 12, 'ESCUDO ATIVO!', '#38bdf8');
          spawnParticles(p.x, p.y, '#38bdf8', 14, 170);
        } else if (p.type === 'frenzy') {
          player.frenzyTimer = 5.0;
          addFloater(p.x, p.y - 12, 'FRENESI JURÁSSICO!', '#ff5400');
          spawnParticles(p.x, p.y, '#ff5400', 18, 210);
        }
        powerups.splice(i, 1);
      }
    }

    // Update particles & floaters
    for (let i = particles.length - 1; i >= 0; i--) {
      const pt = particles[i];
      pt.x += pt.vx * dt;
      pt.y += pt.vy * dt;
      pt.vy += 420 * dt;
      pt.life -= dt;
      if (pt.life <= 0) particles.splice(i, 1);
    }
    for (let i = floaters.length - 1; i >= 0; i--) {
      const fl = floaters[i];
      fl.y -= 42 * dt;
      fl.life -= dt;
      if (fl.life <= 0) floaters.splice(i, 1);
    }

    updateHUD();
  }

  function handleGameOver(hitType) {
    state = 'gameover';
    sfx.gameover();
    triggerShake(11, 0.35);
    spawnParticles(player.x + player.w * 0.5, player.y + player.h * 0.5, '#ff4757', 24, 240);

    const finalScore = Math.floor(score);
    const isRecord = finalScore > saveData.bestScore;
    if (isRecord) saveData.bestScore = finalScore;
    saveData.totalAmber += runAmber;
    persistSave();

    const reasons = {
      log: 'Tropeçou em um tronco pré-histórico!',
      rock: 'Bateu em uma rocha jurássica!',
      ptero: 'Interceptado por um pterodáctilo!',
      meteor: 'Atingido por um fragmento do meteoro!',
    };
    goReason.textContent = reasons[hitType] || 'A onda de choque alcançou você.';
    goScore.textContent = finalScore.toLocaleString('pt-BR');
    goDistance.textContent = `${Math.floor(distance)}m`;
    goAmber.textContent = `◆ ${runAmber}`;
    goSmashed.textContent = String(smashedCount);
    newRecordBadge.classList.toggle('hidden', !isRecord);

    hudTop.classList.add('hidden');
    touchControls.classList.add('hidden');
    screenGameOver.classList.remove('hidden');
    syncMenuStats();
  }

  // --- HUD Sync ---
  function updateHUD() {
    hudScore.textContent = Math.floor(score).toLocaleString('pt-BR');
    hudDistance.textContent = `${Math.floor(distance)}m`;
    hudAmber.textContent = `◆ ${runAmber}`;
    hudBiome.textContent = BIOMES[currentBiomeIdx].name;

    if (combo >= 2) {
      hudCombo.textContent = `x${combo}`;
      hudCombo.classList.remove('hidden');
    } else {
      hudCombo.classList.add('hidden');
    }

    const pct = Math.floor(player.fury);
    dashFill.style.width = `${pct}%`;
    const ready = pct >= 100 && player.dashTimer <= 0;
    btnDash.disabled = !ready;
    btnDash.classList.toggle('ready', ready);
    dashLabel.textContent = player.dashTimer > 0 ? 'ATIVO!' : ready ? 'INVESTIDA!' : `FÚRIA ${pct}%`;

    // Active powerup chips
    let chips = '';
    if (player.shield) chips += '<span class="powerup-chip">🛡 Escudo</span>';
    if (player.magnetTimer > 0) chips += `<span class="powerup-chip">🧲 ${Math.ceil(player.magnetTimer)}s</span>`;
    if (player.frenzyTimer > 0) chips += `<span class="powerup-chip">🔥 ${Math.ceil(player.frenzyTimer)}s</span>`;
    hudPowerups.innerHTML = chips;
  }

  function syncMenuStats() {
    menuBestScore.textContent = saveData.bestScore.toLocaleString('pt-BR');
    menuTotalAmber.textContent = `◆ ${saveData.totalAmber.toLocaleString('pt-BR')}`;
    btnMute.textContent = sfx.muted ? '🔇' : '🔊';
  }

  // --- Rendering ---
  function drawBackground() {
    const b1 = BIOMES[prevBiomeIdx];
    const b2 = BIOMES[currentBiomeIdx];
    const t = biomeBlend;

    // Sky gradient
    const skyGrad = ctx.createLinearGradient(0, 0, 0, groundY);
    skyGrad.addColorStop(0, lerpColor(b1.skyTop, b2.skyTop, t));
    skyGrad.addColorStop(1, lerpColor(b1.skyBottom, b2.skyBottom, t));
    ctx.fillStyle = skyGrad;
    ctx.fillRect(0, 0, viewW, groundY);

    // Giant looming meteor in sky
    const meteorX = viewW * 0.78;
    const meteorY = viewH * 0.17;
    const glowGrad = ctx.createRadialGradient(meteorX, meteorY, 6, meteorX, meteorY, 72);
    glowGrad.addColorStop(0, '#fff7cc');
    glowGrad.addColorStop(0.35, b2.meteorGlow);
    glowGrad.addColorStop(1, 'rgba(255, 80, 0, 0)');
    ctx.fillStyle = glowGrad;
    ctx.beginPath();
    ctx.arc(meteorX, meteorY, 72, 0, Math.PI * 2);
    ctx.fill();

    // Meteor trail
    ctx.save();
    ctx.strokeStyle = 'rgba(255, 224, 130, 0.45)';
    ctx.lineWidth = 14;
    ctx.lineCap = 'round';
    ctx.beginPath();
    ctx.moveTo(meteorX, meteorY);
    ctx.lineTo(meteorX + 110, meteorY - 82);
    ctx.stroke();
    ctx.restore();

    // Ambient sky meteors
    ctx.strokeStyle = 'rgba(255, 220, 140, 0.65)';
    ctx.lineWidth = 2;
    for (const m of bgMeteors) {
      ctx.beginPath();
      ctx.moveTo(m.x, m.y);
      ctx.lineTo(m.x - m.vx * 0.14, m.y - m.vy * 0.14);
      ctx.stroke();
    }

    // Parallax Layer 1: Far mountains / volcanoes
    const farOffset = (distance * 6) % 240;
    ctx.fillStyle = lerpColor(b1.farHill, b2.farHill, t);
    ctx.beginPath();
    ctx.moveTo(0, groundY);
    for (let x = -240; x <= viewW + 240; x += 120) {
      const px = x - farOffset;
      const peakH = 110 + Math.abs(Math.sin((x + 17) * 0.015)) * 75;
      ctx.lineTo(px + 60, groundY - peakH);
      ctx.lineTo(px + 120, groundY - 20);
    }
    ctx.lineTo(viewW, groundY);
    ctx.closePath();
    ctx.fill();

    // Parallax Layer 2: Mid hills & silhouettes
    const midOffset = (distance * 15) % 180;
    ctx.fillStyle = lerpColor(b1.midHill, b2.midHill, t);
    ctx.beginPath();
    ctx.moveTo(0, groundY);
    for (let x = -180; x <= viewW + 180; x += 90) {
      const px = x - midOffset;
      const h = 42 + Math.abs(Math.cos(x * 0.02)) * 38;
      ctx.lineTo(px + 45, groundY - h);
      ctx.lineTo(px + 90, groundY - 8);
    }
    ctx.lineTo(viewW, groundY);
    ctx.closePath();
    ctx.fill();

    // Ground
    ctx.fillStyle = lerpColor(b1.groundBody, b2.groundBody, t);
    ctx.fillRect(0, groundY, viewW, viewH - groundY);

    ctx.fillStyle = lerpColor(b1.groundTop, b2.groundTop, t);
    ctx.fillRect(0, groundY, viewW, 14);

    // Moving ground pebbles / speed stripes
    const stripeOffset = (distance * 26) % 64;
    ctx.fillStyle = 'rgba(255, 255, 255, 0.12)';
    for (let x = -64; x < viewW + 64; x += 64) {
      ctx.fillRect(x - stripeOffset, groundY + 24, 24, 4);
      ctx.fillRect(x - stripeOffset + 32, groundY + 42, 14, 3);
    }
  }

  function drawDino() {
    const dino = getDino();
    const cx = player.x + player.w * 0.5;
    const cy = player.y + player.h;

    // Blink during invulnerability
    if (player.invulnTimer > 0 && player.dashTimer <= 0 && Math.floor(elapsedTime * 18) % 2 === 0) {
      return;
    }

    ctx.save();
    ctx.translate(cx, cy);
    ctx.scale(player.squashX, player.squashY);

    // Dash / Frenzy aura
    if (player.dashTimer > 0 || player.frenzyTimer > 0) {
      const auraColor = player.frenzyTimer > 0 ? 'rgba(255, 71, 87, 0.38)' : 'rgba(255, 168, 0, 0.42)';
      ctx.fillStyle = auraColor;
      ctx.beginPath();
      ctx.ellipse(0, -player.h * 0.5, player.w * 0.85, player.h * 0.72, 0, 0, Math.PI * 2);
      ctx.fill();
    }

    const w = player.w;
    const h = player.h;
    const legSwing = player.onGround ? Math.sin(player.runCycle) * 8 : 5;

    // Shadow on ground
    const heightAboveGround = Math.max(0, groundY - (player.y + player.h));
    const shadowScale = Math.max(0.35, 1 - heightAboveGround / 220);
    ctx.fillStyle = 'rgba(0, 0, 0, 0.28)';
    ctx.beginPath();
    ctx.ellipse(0, heightAboveGround + 2, 22 * shadowScale, 5 * shadowScale, 0, 0, Math.PI * 2);
    ctx.fill();

    // Tail
    ctx.fillStyle = dino.accentColor;
    ctx.beginPath();
    ctx.moveTo(-w * 0.35, -h * 0.42);
    ctx.lineTo(-w * 0.78, -h * 0.58 + Math.sin(player.runCycle) * 3);
    ctx.lineTo(-w * 0.3, -h * 0.22);
    ctx.closePath();
    ctx.fill();

    // Back leg
    ctx.fillStyle = dino.accentColor;
    ctx.fillRect(-10 - legSwing * 0.6, -16, 10, 16);

    // Main Body
    ctx.fillStyle = dino.bodyColor;
    ctx.beginPath();
    ctx.roundRect(-w * 0.42, -h * 0.72, w * 0.78, h * 0.56, 12);
    ctx.fill();

    // Belly highlight
    ctx.fillStyle = dino.bellyColor;
    ctx.beginPath();
    ctx.roundRect(-w * 0.2, -h * 0.52, w * 0.42, h * 0.3, 8);
    ctx.fill();

    // Front leg
    ctx.fillStyle = dino.bodyColor;
    ctx.fillRect(2 + legSwing * 0.6, -16, 10, 16);

    // Head
    const headY = player.sliding ? -h * 0.82 : -h * 1.02;
    const headX = player.sliding ? w * 0.14 : w * 0.04;
    ctx.fillStyle = dino.bodyColor;
    ctx.beginPath();
    ctx.roundRect(headX, headY, w * 0.54, h * 0.44, 10);
    ctx.fill();

    // Species details
    if (dino.id === 'trike') {
      // Frill + Horn
      ctx.fillStyle = dino.accentColor;
      ctx.beginPath();
      ctx.arc(headX + 2, headY + 12, 11, Math.PI * 0.5, Math.PI * 1.6);
      ctx.fill();
      ctx.fillStyle = '#fff5db';
      ctx.beginPath();
      ctx.moveTo(headX + w * 0.5, headY + 6);
      ctx.lineTo(headX + w * 0.72, headY - 2);
      ctx.lineTo(headX + w * 0.5, headY + 14);
      ctx.closePath();
      ctx.fill();
    } else if (dino.id === 'velo') {
      // Sleek feather crest
      ctx.fillStyle = '#ffe066';
      ctx.beginPath();
      ctx.moveTo(headX + 4, headY);
      ctx.lineTo(headX - 8, headY - 8);
      ctx.lineTo(headX + 12, headY + 2);
      ctx.closePath();
      ctx.fill();
    } else {
      // Rex dorsal spikes
      ctx.fillStyle = dino.accentColor;
      ctx.fillRect(-w * 0.3, -h * 0.8, 7, 7);
      ctx.fillRect(-w * 0.14, -h * 0.82, 7, 7);
    }

    // Eye
    ctx.fillStyle = '#ffffff';
    ctx.beginPath();
    ctx.arc(headX + w * 0.34, headY + h * 0.14, 4.5, 0, Math.PI * 2);
    ctx.fill();
    ctx.fillStyle = '#140c1c';
    ctx.beginPath();
    ctx.arc(headX + w * 0.36, headY + h * 0.14, 2.2, 0, Math.PI * 2);
    ctx.fill();

    // Shield bubble
    if (player.shield) {
      ctx.strokeStyle = 'rgba(56, 189, 248, 0.9)';
      ctx.fillStyle = 'rgba(56, 189, 248, 0.16)';
      ctx.lineWidth = 2.5;
      ctx.beginPath();
      ctx.arc(0, -h * 0.52, Math.max(w, h) * 0.72, 0, Math.PI * 2);
      ctx.fill();
      ctx.stroke();
    }

    ctx.restore();
  }

  function drawObstacles() {
    for (const o of obstacles) {
      if (o.type === 'log') {
        ctx.fillStyle = '#5c3824';
        ctx.beginPath();
        ctx.roundRect(o.x, o.y + 8, o.w, o.h - 8, 8);
        ctx.fill();
        ctx.fillStyle = '#8b5738';
        ctx.beginPath();
        ctx.ellipse(o.x + 8, o.y + o.h * 0.58, 6, 12, 0, 0, Math.PI * 2);
        ctx.fill();
        // Spiky fern on top
        ctx.fillStyle = '#2ecc71';
        ctx.beginPath();
        ctx.moveTo(o.x + 14, o.y + 10);
        ctx.lineTo(o.x + 22, o.y - 2);
        ctx.lineTo(o.x + 30, o.y + 10);
        ctx.fill();
      } else if (o.type === 'rock') {
        ctx.fillStyle = currentBiomeIdx === 2 ? '#4d232b' : '#574b59';
        ctx.beginPath();
        ctx.moveTo(o.x + 4, o.y + o.h);
        ctx.lineTo(o.x + 12, o.y + 8);
        ctx.lineTo(o.x + o.w * 0.55, o.y);
        ctx.lineTo(o.x + o.w - 6, o.y + 18);
        ctx.lineTo(o.x + o.w, o.y + o.h);
        ctx.closePath();
        ctx.fill();

        if (currentBiomeIdx === 2) {
          // Glowing lava cracks
          ctx.strokeStyle = '#ff6b2b';
          ctx.lineWidth = 2;
          ctx.beginPath();
          ctx.moveTo(o.x + o.w * 0.45, o.y + 14);
          ctx.lineTo(o.x + o.w * 0.38, o.y + o.h * 0.6);
          ctx.lineTo(o.x + o.w * 0.55, o.y + o.h - 8);
          ctx.stroke();
        }
      } else if (o.type === 'ptero') {
        const wingY = Math.sin(o.wingPhase) * 12;
        ctx.save();
        ctx.translate(o.x + o.w * 0.5, o.y + o.h * 0.5);
        // Wings
        ctx.fillStyle = '#9b3d59';
        ctx.beginPath();
        ctx.moveTo(-18, 0);
        ctx.lineTo(2, -16 + wingY);
        ctx.lineTo(18, 2);
        ctx.closePath();
        ctx.fill();
        // Body + Beak
        ctx.fillStyle = '#c8506b';
        ctx.beginPath();
        ctx.ellipse(0, 2, 16, 7, 0, 0, Math.PI * 2);
        ctx.fill();
        ctx.fillStyle = '#ffcf56';
        ctx.beginPath();
        ctx.moveTo(-14, 0);
        ctx.lineTo(-28, 4);
        ctx.lineTo(-14, 7);
        ctx.closePath();
        ctx.fill();
        ctx.restore();
      } else if (o.type === 'meteor') {
        if (o.warnTimer > 0) {
          // Warning indicator at top of screen
          const pulse = 0.65 + 0.35 * Math.sin(elapsedTime * 28);
          ctx.fillStyle = `rgba(255, 71, 87, ${pulse})`;
          ctx.beginPath();
          ctx.arc(o.x, 78, 16, 0, Math.PI * 2);
          ctx.fill();
          ctx.fillStyle = '#fff';
          ctx.font = '900 18px system-ui';
          ctx.textAlign = 'center';
          ctx.textBaseline = 'middle';
          ctx.fillText('!', o.x, 79);
        } else {
          ctx.fillStyle = '#ff5400';
          ctx.beginPath();
          ctx.arc(o.x + o.w * 0.5, o.y + o.h * 0.5, o.w * 0.52, 0, Math.PI * 2);
          ctx.fill();
          ctx.fillStyle = '#ffe066';
          ctx.beginPath();
          ctx.arc(o.x + o.w * 0.45, o.y + o.h * 0.45, o.w * 0.28, 0, Math.PI * 2);
          ctx.fill();
        }
      }
    }
  }

  function drawCollectiblesAndPowerups() {
    // Collectibles
    for (const c of collectibles) {
      const y = c.y + Math.sin(c.bob) * 4;
      if (c.type === 'egg') {
        ctx.fillStyle = '#fff5d6';
        ctx.beginPath();
        ctx.ellipse(c.x, y, 11, 14, 0, 0, Math.PI * 2);
        ctx.fill();
        ctx.fillStyle = '#ff8c1a';
        ctx.beginPath();
        ctx.arc(c.x - 3, y - 2, 3, 0, Math.PI * 2);
        ctx.arc(c.x + 4, y + 4, 2.5, 0, Math.PI * 2);
        ctx.fill();
      } else {
        // Golden Amber Diamond
        ctx.save();
        ctx.translate(c.x, y);
        ctx.fillStyle = '#ffb800';
        ctx.beginPath();
        ctx.moveTo(0, -12);
        ctx.lineTo(10, 0);
        ctx.lineTo(0, 12);
        ctx.lineTo(-10, 0);
        ctx.closePath();
        ctx.fill();
        ctx.fillStyle = '#fff3b0';
        ctx.beginPath();
        ctx.moveTo(0, -6);
        ctx.lineTo(4, 0);
        ctx.lineTo(0, 6);
        ctx.lineTo(-4, 0);
        ctx.closePath();
        ctx.fill();
        ctx.restore();
      }
    }

    // Powerups
    const meta = {
      magnet: { bg: '#9333ea', icon: '🧲' },
      shield: { bg: '#0284c7', icon: '🛡' },
      frenzy: { bg: '#dc2626', icon: '🔥' },
    };
    for (const p of powerups) {
      const y = p.y + Math.sin(p.bob) * 5;
      const m = meta[p.type];
      ctx.fillStyle = m.bg;
      ctx.beginPath();
      ctx.arc(p.x, y, p.r, 0, Math.PI * 2);
      ctx.fill();
      ctx.strokeStyle = '#ffffff';
      ctx.lineWidth = 2;
      ctx.stroke();
      ctx.font = '16px system-ui';
      ctx.textAlign = 'center';
      ctx.textBaseline = 'middle';
      ctx.fillText(m.icon, p.x, y + 1);
    }
  }

  function drawParticlesAndFloaters() {
    for (const pt of particles) {
      ctx.globalAlpha = Math.max(0, pt.life / pt.maxLife);
      ctx.fillStyle = pt.color;
      ctx.beginPath();
      ctx.arc(pt.x, pt.y, pt.size, 0, Math.PI * 2);
      ctx.fill();
    }
    ctx.globalAlpha = 1;

    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    for (const fl of floaters) {
      ctx.globalAlpha = Math.max(0, fl.life / fl.maxLife);
      ctx.font = '900 15px system-ui';
      ctx.fillStyle = 'rgba(0,0,0,0.55)';
      ctx.fillText(fl.text, fl.x + 1, fl.y + 1);
      ctx.fillStyle = fl.color;
      ctx.fillText(fl.text, fl.x, fl.y);
    }
    ctx.globalAlpha = 1;
  }

  function render() {
    ctx.save();
    if (shakeTime > 0) {
      const dx = (Math.random() - 0.5) * shakeMag * 2;
      const dy = (Math.random() - 0.5) * shakeMag * 2;
      ctx.translate(dx, dy);
    }

    drawBackground();
    drawCollectiblesAndPowerups();
    drawObstacles();
    drawDino();
    drawParticlesAndFloaters();

    ctx.restore();
  }

  // --- Main Loop ---
  let lastFrame = performance.now();
  function loop(now) {
    const dt = Math.min(0.05, (now - lastFrame) / 1000);
    lastFrame = now;
    update(dt);
    render();
    requestAnimationFrame(loop);
  }

  // --- Flow Transitions ---
  function startGame() {
    sfx.unlock();
    resetRun();
    state = 'playing';
    screenMenu.classList.add('hidden');
    screenPause.classList.add('hidden');
    screenGameOver.classList.add('hidden');
    hudTop.classList.remove('hidden');
    touchControls.classList.remove('hidden');
  }

  function pauseGame() {
    if (state !== 'playing') return;
    state = 'paused';
    screenPause.classList.remove('hidden');
  }

  function resumeGame() {
    if (state !== 'paused') return;
    state = 'playing';
    screenPause.classList.add('hidden');
    lastFrame = performance.now();
  }

  function showMenu() {
    state = 'menu';
    syncMenuStats();
    hudTop.classList.add('hidden');
    touchControls.classList.add('hidden');
    screenPause.classList.add('hidden');
    screenGameOver.classList.add('hidden');
    screenMenu.classList.remove('hidden');
  }

  // --- Input Handling (Touch Gestures + Buttons + Keyboard) ---
  let slideHeld = false;
  let touchStartX = 0;
  let touchStartY = 0;
  let touchHandled = false;

  canvas.addEventListener('touchstart', (e) => {
    if (state !== 'playing') return;
    const t = e.changedTouches[0];
    touchStartX = t.clientX;
    touchStartY = t.clientY;
    touchHandled = false;
  }, { passive: true });

  canvas.addEventListener('touchmove', (e) => {
    if (state !== 'playing' || touchHandled) return;
    const t = e.changedTouches[0];
    const dx = t.clientX - touchStartX;
    const dy = t.clientY - touchStartY;
    if (Math.abs(dx) > 36 && dx > Math.abs(dy)) {
      activateDash();
      touchHandled = true;
    } else if (dy > 32) {
      startSlideOrFastFall(0.55);
      touchHandled = true;
    } else if (dy < -32) {
      requestJump();
      touchHandled = true;
    }
  }, { passive: true });

  canvas.addEventListener('touchend', () => {
    if (state !== 'playing') return;
    if (!touchHandled) {
      requestJump();
    }
  }, { passive: true });

  // Pointer click on canvas for desktop quick testing
  canvas.addEventListener('mousedown', (e) => {
    if (state !== 'playing' || e.button !== 0) return;
    requestJump();
  });

  // On-screen mobile buttons
  btnJump.addEventListener('pointerdown', (e) => {
    e.preventDefault();
    requestJump();
  });

  btnSlide.addEventListener('pointerdown', (e) => {
    e.preventDefault();
    slideHeld = true;
    startSlideOrFastFall(0.6);
  });
  const releaseSlide = () => { slideHeld = false; };
  btnSlide.addEventListener('pointerup', releaseSlide);
  btnSlide.addEventListener('pointercancel', releaseSlide);
  btnSlide.addEventListener('pointerleave', releaseSlide);

  btnDash.addEventListener('pointerdown', (e) => {
    e.preventDefault();
    activateDash();
  });

  // Keyboard controls
  window.addEventListener('keydown', (e) => {
    if (e.repeat) return;
    if (e.code === 'Space' || e.code === 'ArrowUp' || e.code === 'KeyW') {
      e.preventDefault();
      if (state === 'playing') requestJump();
      else if (state === 'menu' || state === 'gameover') startGame();
    } else if (e.code === 'ArrowDown' || e.code === 'KeyS') {
      e.preventDefault();
      slideHeld = true;
      startSlideOrFastFall(0.6);
    } else if (e.code === 'ArrowRight' || e.code === 'KeyD' || e.code === 'ShiftLeft' || e.code === 'ShiftRight') {
      e.preventDefault();
      activateDash();
    } else if (e.code === 'KeyP' || e.code === 'Escape') {
      if (state === 'playing') pauseGame();
      else if (state === 'paused') resumeGame();
    }
  });

  window.addEventListener('keyup', (e) => {
    if (e.code === 'ArrowDown' || e.code === 'KeyS') {
      slideHeld = false;
    }
  });

  // UI buttons
  dinoCards.forEach((card) => {
    card.classList.toggle('selected', card.dataset.dino === selectedDinoId);
    card.addEventListener('click', () => {
      selectedDinoId = card.dataset.dino;
      saveData.selectedDino = selectedDinoId;
      persistSave();
      dinoCards.forEach((c) => c.classList.toggle('selected', c.dataset.dino === selectedDinoId));
    });
  });

  btnStart.addEventListener('click', startGame);
  btnPause.addEventListener('click', pauseGame);
  btnResume.addEventListener('click', resumeGame);
  btnPauseRestart.addEventListener('click', startGame);
  btnPauseMenu.addEventListener('click', showMenu);
  btnRetry.addEventListener('click', startGame);
  btnGoMenu.addEventListener('click', showMenu);

  btnMute.addEventListener('click', () => {
    sfx.unlock();
    const muted = sfx.toggleMute();
    btnMute.textContent = muted ? '🔇' : '🔊';
  });

  // --- Init ---
  syncMenuStats();
  resetRun();
  requestAnimationFrame(loop);
})();
