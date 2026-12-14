import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const OUT = path.dirname(fileURLToPath(import.meta.url));
fs.mkdirSync(OUT, { recursive: true });

const C = {
  bg: '#08111f', panel: '#101d2d', raised: '#18283c', card: '#20334a', line: '#30465f',
  text: '#ecf3fb', muted: '#91a5bc', blue: '#39a7ff', blueSoft: '#a7dcff', red: '#ff6576',
  amber: '#ffb84d', green: '#4ed597', cyan: '#73e2ff', room: '#e0d7c4', wood: '#8d7355',
};
const esc = (s) => String(s).replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;');
const t = (x, y, value, size = 16, fill = C.text, weight = 500, anchor = 'start', family = 'Inter, Segoe UI, Arial, sans-serif') =>
  `<text x="${x}" y="${y}" fill="${fill}" font-family="${family}" font-size="${size}" font-weight="${weight}" text-anchor="${anchor}">${esc(value)}</text>`;
const r = (x, y, w, h, fill, radius = 14, stroke = 'none', sw = 1) =>
  `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${radius}" fill="${fill}" stroke="${stroke}" stroke-width="${sw}"/>`;
const chip = (x, y, w, label, color, fill = '#18283c') => `${r(x, y, w, 26, fill, 13, color, 1)}${t(x + w / 2, y + 18, label, 11, color, 700, 'middle')}`;
const button = (x, y, w, label, color = C.blue) => `${r(x, y, w, 48, color, 13)}${t(x + w / 2, y + 30, label, 14, '#07111e', 750, 'middle')}`;
const divider = (x1, y1, x2, y2, color = C.line, width = 1) => `<path d="M${x1} ${y1}H${x2}" stroke="${color}" stroke-width="${width}"/>`;

function defs(id) {
  return `<defs>
    <linearGradient id="room" x1="0" y1="0" x2="0.9" y2="1"><stop stop-color="#efe8d8"/><stop offset=".62" stop-color="#d5cbb8"/><stop offset="1" stop-color="#aa9b83"/></linearGradient>
    <linearGradient id="night-${id}" x1="0" y1="0" x2="0" y2="1"><stop stop-color="#0c1c30"/><stop offset="1" stop-color="#07111e"/></linearGradient>
    <linearGradient id="hud" x1="0" y1="0" x2="0" y2="1"><stop stop-color="#08111f" stop-opacity=".94"/><stop offset="1" stop-color="#08111f" stop-opacity="0"/></linearGradient>
    <radialGradient id="glow-${id}"><stop stop-color="#39a7ff" stop-opacity=".46"/><stop offset="1" stop-color="#39a7ff" stop-opacity="0"/></radialGradient>
    <filter id="soft-${id}" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="8"/></filter>
    <pattern id="grid-${id}" width="24" height="24" patternUnits="userSpaceOnUse"><path d="M24 0H0V24" fill="none" stroke="#6c8cac" stroke-opacity=".13" stroke-width="1"/></pattern>
  </defs>`;
}

function room() {
  return `<g>
    <rect x="0" y="142" width="430" height="520" fill="url(#room)"/>
    <path d="M0 464H430V650H0Z" fill="#c8baa2"/>
    <path d="M0 474L430 435V478L0 520Z" fill="#b8a88e" opacity=".72"/>
    <path d="M0 504L430 466" stroke="#f3ead7" stroke-opacity=".55" stroke-width="3"/>
    <path d="M0 607L430 565" stroke="#a18e73" stroke-opacity=".52" stroke-width="2"/>
    <path d="M24 625L24 659M402 588L402 659" stroke="#705f4b" stroke-width="8" opacity=".65"/>
    <path d="M325 204V417M341 204V417" stroke="#fff9e8" stroke-opacity=".55" stroke-width="2"/>
    <rect x="318" y="190" width="101" height="187" fill="#f7f0e0" opacity=".50"/>
    <path d="M0 142H430" stroke="#fff7e6" stroke-opacity=".54" stroke-width="2"/>
  </g>`;
}

function fortress(x = 0, y = 0, scale = 1, flag = C.blue, modes = ['#ff6576', '#ffb84d', '#4ed597']) {
  return `<g transform="translate(${x} ${y}) scale(${scale})">
    <ellipse cx="80" cy="166" rx="88" ry="15" fill="#07111e" opacity=".22"/>
    <rect x="4" y="79" width="152" height="77" rx="7" fill="#17283b" stroke="#425872" stroke-width="2"/>
    <path d="M-2 79L16 48H147L165 79Z" fill="#263b52" stroke="#536982" stroke-width="2"/>
    <path d="M16 48L51 31H132L147 48Z" fill="#314960"/>
    <rect x="19" y="55" width="122" height="18" rx="4" fill="#0c1726"/>
    ${t(80, 68, 'HQ  /  PORT HOUSE', 9, '#d6e8f8', 800, 'middle', 'Space Grotesk, Inter, Arial, sans-serif')}
    ${[0,1,2].map((i) => {
      const gx = 25 + i * 43;
      const label = ['23', '80', '443'][i];
      return `${r(gx, 89, 32, 54, '#0a1320', 4, '#4a6078', 1)}<rect x="${gx+3}" y="94" width="26" height="42" rx="3" fill="#18283c" stroke="${modes[i]}" stroke-width="2"/><path d="M${gx+8} 100V132M${gx+16} 100V132M${gx+24} 100V132" stroke="${modes[i]}" stroke-width="3" opacity=".9"/>${t(gx+16, 151, label, 9, '#cfe0ee', 700, 'middle', 'IBM Plex Mono, Consolas, monospace')}`;
    }).join('')}
    <path d="M-7 157H167L157 170H4Z" fill="#263b52"/>
    <path d="M146 40V3" stroke="#a7bfd7" stroke-width="3"/>
    <path d="M149 6L177 13L149 27Z" fill="${flag}"/>
    <circle cx="21" cy="82" r="4" fill="${C.blueSoft}"/>
  </g>`;
}

function clockAndPlant() {
  return `<g>
    <ellipse cx="102" cy="482" rx="55" ry="8" fill="#07111e" opacity=".16"/>
    <circle cx="102" cy="412" r="46" fill="#8e6545" stroke="#65472f" stroke-width="5"/>
    <circle cx="102" cy="412" r="37" fill="#eee2c9"/>
    <circle cx="102" cy="412" r="3" fill="#202c37"/>
    <path d="M102 412L102 387M102 412L123 420" stroke="#263342" stroke-width="3" stroke-linecap="round"/>
    <circle cx="102" cy="412" r="2" fill="#263342"/>
    <path d="M52 461Q102 449 152 461V477Q102 488 52 477Z" fill="#806349"/>
    <path d="M315 479L330 416L384 416L400 479Z" fill="#bc5a3e"/>
    <ellipse cx="357" cy="415" rx="27" ry="8" fill="#553c29"/>
    <path d="M357 416Q320 378 334 347Q357 365 357 410Q358 359 385 342Q392 381 357 416Q371 370 407 372Q397 406 357 416Z" fill="#2e7a54"/>
    <path d="M360 413Q348 362 356 332M354 410Q333 369 326 355M360 409Q380 370 395 357" stroke="#79bd85" stroke-width="3"/>
  </g>`;
}

function header({role, phase, time, credits, accent, step}) {
  const roleText = role === 'BLUE' ? 'BLUE  /  DEFENDER' : role === 'RED' ? 'RED  /  ATTACKER' : 'MATCH REPORT';
  const phases = ['BUILD','HIDE','RECON','BATTLE','REPORT'];
  return `<g>
    <rect x="0" y="0" width="430" height="150" fill="url(#hud)"/>
    <circle cx="28" cy="31" r="5" fill="${accent}"/><text x="42" y="36" fill="#eaf2fb" font-family="Space Grotesk,Inter,Arial,sans-serif" font-size="13" font-weight="750" letter-spacing=".6">IoT SIEGE</text>
    ${chip(256, 17, 148, roleText, accent, '#111f30')}
    <rect x="22" y="59" width="386" height="1" fill="#ffffff" opacity=".15"/>
    ${phases.map((p,i)=>`${r(22+i*78,72,70,5,i<=step?accent:'#31445a',3)}${t(57+i*78,92,p,8,i===step?C.text:C.muted,750,'middle','IBM Plex Mono,Consolas,monospace')}`).join('')}
    ${t(24,125,phase.toUpperCase(),18,C.text,800,'start','Space Grotesk,Inter,Arial,sans-serif')}
    ${chip(258, 104, 64, time, C.text, '#101d2d')}
    ${credits ? `${t(337, 116, 'CREDITS', 8, C.muted, 700, 'middle','IBM Plex Mono,Consolas,monospace')}${t(382, 125, credits, 16, C.amber, 800, 'middle','IBM Plex Mono,Consolas,monospace')}` : ''}
  </g>`;
}

function sheet(title, subtitle, inner, accent = C.blue, y = 622) {
  return `<g>
    <path d="M0 ${y+16}Q0 ${y} 18 ${y}H412Q430 ${y} 430 ${y+18}V932H0Z" fill="#0c1726" stroke="#30465f" stroke-width="1"/>
    <rect x="24" y="${y+18}" width="32" height="4" rx="2" fill="#7890a8" opacity=".7"/>
    ${t(24, y+53, title.toUpperCase(), 13, C.text, 800, 'start','Space Grotesk,Inter,Arial,sans-serif')}
    ${subtitle ? t(24, y+76, subtitle, 11, C.muted, 500) : ''}
    <circle cx="404" cy="${y+48}" r="5" fill="${accent}"/>
    ${inner}
    <rect x="155" y="908" width="120" height="5" rx="3" fill="#d7e1ec" opacity=".86"/>
  </g>`;
}

function screen({id, title, role, phase, time, credits, accent, step, art, panel, report = false}) {
  const bg = report ? `<rect width="430" height="932" fill="url(#night-${id})"/><rect width="430" height="932" fill="url(#grid-${id})" opacity=".35"/>` : `<rect width="430" height="932" fill="#091422"/>${room()}`;
  return `<svg xmlns="http://www.w3.org/2000/svg" width="430" height="932" viewBox="0 0 430 932" role="img" aria-labelledby="title desc">
  <title id="title">${esc(title)} — IoT Siege</title><desc id="desc">Maquette visuelle mobile, rôle ${role}, phase ${phase}. Design uniquement, sans logique de jeu.</desc>${defs(id)}${bg}
  ${header({role,phase,time,credits,accent,step})}${art || ''}${panel || ''}
  </svg>`;
}

const status = (label, value, color) => `${t(24, 0, '', 1)}${t(24, 0, '', 1)}`;

const screens = [
  {
    id:'build', file:'01_build.svg', title:'Build — déployer la base', role:'BLUE', phase:'Build', time:'02:00', credits:'10', accent:C.blue, step:0,
    art:`${chip(22,162,118,'SURFACE LOCKED',C.green,'#102722')}${t(80,212,'Tap a clear surface',12,'#11202c',700,'middle')}${fortress(146,285,.88,C.blue)}<path d="M212 430L212 475" stroke="${C.blue}" stroke-width="2" stroke-dasharray="5 5"/><circle cx="212" cy="430" r="5" fill="${C.blue}"/>${r(254,342,122,47,'#122238',10,'#49749a',1)}${t(315,362,'HQ / ROUTER',10,C.blueSoft,750,'middle')}${t(315,379,'Place + rotate',10,C.text,600,'middle')}`,
    panel:sheet('Deploy your base','Choose one of four linked device models',`${[ ['Router','HQ',C.blue],['Camera','Watchtower',C.cyan],['Plug','Power',C.amber],['Speaker','Radio',C.green] ].map((a,i)=>`${r(22+i*97,718,88,85,'#142338',12,'#2b4058',1)}<circle cx="${66+i*97}" cy="746" r="15" fill="#20364d" stroke="${a[2]}" stroke-width="2"/>${t(66+i*97,751,['⌁','◉','ϟ','◌'][i],15,a[2],700,'middle')}${t(66+i*97,778,a[0],10,C.text,700,'middle')}${t(66+i*97,794,a[1],8,C.muted,600,'middle')}`).join('')}${button(24,824,382,'PLACE DEVICE',C.blue)}${t(24,887,'0 / 4 PLACED  ·  10 CREDITS AVAILABLE',9,C.muted,700,'start','IBM Plex Mono,Consolas,monospace')}`,C.blue)
  },
  {
    id:'hide', file:'02_hide.svg', title:'Hide — camoufler un appareil', role:'BLUE', phase:'Hide', time:'01:30', credits:'8', accent:C.blue, step:1,
    art:`${clockAndPlant()}${r(24,170,182,42,'#102338',11,'#34506b',1)}${t(115,188,'HIDE DEVICE',10,C.blueSoft,800,'middle')}${t(115,204,'Choose a real object',10,C.text,600,'middle')}<circle cx="102" cy="412" r="60" fill="none" stroke="${C.cyan}" stroke-width="2" stroke-dasharray="5 5"/><circle cx="102" cy="412" r="72" fill="none" stroke="${C.cyan}" stroke-opacity=".45" stroke-width="1"/>${chip(57,508,93,'CLOCK  /  92%',C.cyan,'#102a37')}${chip(293,508,99,'PLANT  /  64%',C.green,'#172a26')}`,
    panel:sheet('Choose a hiding spot','The AI can reveal a device when it recognizes its object',`${r(24,716,382,50,'#132339',12,'#30465f',1)}${t(44,737,'Clock on desk',12,C.text,700)}${t(44,754,'Detection confidence  ·  92%',10,C.muted,500)}${chip(332,728,60,'SELECT',C.cyan,'#123042')}${r(24,776,382,50,'#132339',12,'#30465f',1)}${t(44,797,'Potted plant',12,C.text,700)}${t(44,814,'Detection confidence  ·  64%',10,C.muted,500)}${chip(332,788,60,'SELECT',C.green,'#122b25')}${button(24,842,382,'HIDE DEVICE',C.blue)}${t(24,901,'DEVICE STAYS INVISIBLE UNTIL RECOGNIZED',8,C.muted,700,'start','IBM Plex Mono,Consolas,monospace')}`,C.blue)
  },
  {
    id:'inspect', file:'03_device_inspector.svg', title:'Inspect — port-house details', role:'BLUE', phase:'Build', time:'01:18', credits:'6', accent:C.blue, step:0,
    art:`${fortress(149,190,1.02,C.blue)}${t(57,405,'23 / TELNET',9,C.red,800,'middle','IBM Plex Mono,Consolas,monospace')}${t(215,405,'80 / HTTP',9,C.amber,800,'middle','IBM Plex Mono,Consolas,monospace')}${t(373,405,'443 / HTTPS',9,C.green,800,'middle','IBM Plex Mono,Consolas,monospace')}${r(36,432,358,48,'#f4ebd9',10,'#9e8d73',1)}${t(53,452,'Tap gate to inspect service, version and CVE',10,'#213447',700)}${t(53,470,'Open ports glow by risk  ·  closed port = solid wall',9,'#586878',500)}`,
    panel:sheet('Router  ·  HQ','192.168.56.1  /  Blue owned',`${r(24,717,382,34,'#132338',9)}${t(40,739,'23  TELNET',11,C.text,700,'start','IBM Plex Mono,Consolas,monospace')}${chip(328,721,62,'EXPOSED',C.red,'#351921')}${r(24,758,382,34,'#132338',9)}${t(40,780,'80  HTTP',11,C.text,700,'start','IBM Plex Mono,Consolas,monospace')}${chip(328,762,62,'REVIEW',C.amber,'#342719')}${r(24,799,382,34,'#132338',9)}${t(40,821,'443  HTTPS',11,C.text,700,'start','IBM Plex Mono,Consolas,monospace')}${chip(328,803,62,'SAFE',C.green,'#142d24')}${button(24,846,184,'CLOSE GATE',C.blue)}${r(220,846,186,48,'#142338',13,C.line,1)}${t(313,876,'DEVICE DETAILS',11,C.text,750,'middle')}`,C.blue)
  },
  {
    id:'recon', file:'04_recon.svg', title:'Recon — recherche de fantôme', role:'RED', phase:'Recon', time:'00:42', credits:'7', accent:C.red, step:2,
    art:`${clockAndPlant()}<circle cx="102" cy="412" r="58" fill="url(#glow-recon)" opacity=".7"/><circle cx="102" cy="412" r="72" fill="none" stroke="${C.cyan}" stroke-width="2"/><circle cx="102" cy="412" r="92" fill="none" stroke="${C.cyan}" stroke-opacity=".5" stroke-width="1.5" stroke-dasharray="6 8"/><path d="M102 321V503M11 412H193" stroke="${C.cyan}" stroke-opacity=".55" stroke-width="1"/><circle cx="102" cy="412" r="52" fill="none" stroke="${C.red}" stroke-width="2" stroke-dasharray="3 5"/>${r(174,327,199,61,'#102336',10,'#3c7086',1)}${t(191,350,'AI RECOGNIZED',9,C.cyan,800,'start','IBM Plex Mono,Consolas,monospace')}${t(191,373,'Clock  ·  92%',15,C.text,800)}${chip(204,404,144,'GHOST REVEALED',C.cyan,'#123042')}`,
    panel:sheet('Scout drone  ·  2 energy','Move closer to a ghost to speed up the radar ring',`${r(24,718,382,66,'#132338',12,'#30465f',1)}${t(44,742,'TARGET LOCK',9,C.cyan,800,'start','IBM Plex Mono,Consolas,monospace')}${t(44,765,'Hidden device near the clock',12,C.text,700)}${chip(321,735,68,'92%',C.cyan,'#123042')}${r(24,796,382,40,'#101d2d',9)}<rect x="24" y="796" width="300" height="40" rx="9" fill="#0e2937"/>${t(42,821,'RECON PROGRESS',9,C.muted,700,'start','IBM Plex Mono,Consolas,monospace')}${t(386,821,'92%',10,C.cyan,800,'end','IBM Plex Mono,Consolas,monospace')}${button(24,848,382,'REVEAL DEVICE',C.red)}${t(24,899,'VISUAL RECON ONLY  ·  LAB DATA COMES FROM SERVER',8,C.muted,700,'start','IBM Plex Mono,Consolas,monospace')}`,C.red)
  },
  {
    id:'battle', file:'05_attack_cards.svg', title:'Battle — cartes d’attaque', role:'RED', phase:'Battle', time:'00:15', credits:'7', accent:C.red, step:3,
    art:`${fortress(152,205,.96,C.blue)}${r(28,170,374,49,'#351923',11,'#8b3542',1)}${t(45,190,'WEAKNESS CONFIRMED',9,'#ff9aa5',800,'start','IBM Plex Mono,Consolas,monospace')}${t(45,210,'Telnet open  ·  factory login works',12,C.text,700)}<circle cx="228" cy="411" r="96" fill="none" stroke="${C.red}" stroke-opacity=".8" stroke-width="2"/><circle cx="228" cy="411" r="109" fill="none" stroke="${C.red}" stroke-opacity=".4" stroke-width="1" stroke-dasharray="5 7"/><path d="M214 302L242 302M214 520L242 520M119 411H143M313 411H337" stroke="${C.red}" stroke-width="3"/>${chip(143,534,166,'TARGET  /  WATCHTOWER',C.red,'#311b27')}`,
    panel:sheet('Attack hand  ·  7 energy','A card only works when its real weakness is confirmed',`${[
      ['DRONE SWARM','Telnet + factory login',4,C.red,'READY'],
      ['SAPPER','Known vulnerable version',5,C.amber,'LOCKED'],
      ['SCOUT DRONE','Starts recon phase',2,C.cyan,'USED'],
    ].map((a,i)=>`${r(24+i*128,714,118,124,'#142338',12,'#354a61',1)}${chip(34+i*128,724,98,a[4],a[3],'#101d2d')}${t(83+i*128,776,a[0],10,C.text,800,'middle')}${t(83+i*128,797,a[1].split(' + ')[0],8,C.muted,600,'middle')}${t(83+i*128,811,a[1].split(' + ')[1]||'',8,C.muted,600,'middle')}${t(83+i*128,829,`${a[2]} ENERGY`,9,a[3],800,'middle','IBM Plex Mono,Consolas,monospace')}`).join('')}${button(24,850,382,'PLAY SELECTED CARD',C.red)}${t(24,900,'ATTACKS ARE ANIMATIONS  ·  NO EXPLOIT CODE RUNS',8,C.muted,700,'start','IBM Plex Mono,Consolas,monospace')}`,C.red)
  },
  {
    id:'defend', file:'06_defenses.svg', title:'Battle — protections et firewall', role:'BLUE', phase:'Battle', time:'00:15', credits:'3', accent:C.blue, step:3,
    art:`${fortress(22,270,.62,C.blue)}${fortress(274,270,.62,C.red)}<path d="M141 337H286" stroke="${C.cyan}" stroke-width="8" stroke-opacity=".22"/><path d="M141 337H286" stroke="${C.cyan}" stroke-width="2" stroke-dasharray="6 6"/><rect x="180" y="283" width="62" height="108" rx="8" fill="#39a7ff" fill-opacity=".12" stroke="${C.blue}" stroke-width="2"/><path d="M187 298H235M187 320H235M187 342H235M187 364H235" stroke="${C.cyan}" stroke-width="2"/>${chip(152,417,120,'PATH BLOCKED',C.blue,'#12263a')}${r(28,463,374,54,'#122137',10,'#30465f',1)}${t(48,485,'WORM ROUTE',9,C.muted,700,'start','IBM Plex Mono,Consolas,monospace')}${t(48,506,'Blocked at firewall  ·  health stable',12,C.text,700)}`,
    panel:sheet('Choose a real fix  ·  3 credits','The server confirms each fix with a re-scan',`${[
      ['FIREWALL','Blocks this path',2,C.blue],['STREAM PASSWORD','Protects camera stream',2,C.cyan],
      ['REBUILD','Reset with fixes',3,C.amber],['QUARANTINE','Take device offline',1,C.red],
    ].map((a,i)=>{const x=24+(i%2)*195,y=715+Math.floor(i/2)*63;return `${r(x,y,187,53,'#142338',10,'#30465f',1)}<circle cx="${x+24}" cy="${y+26}" r="10" fill="${a[3]}" opacity=".18" stroke="${a[3]}" stroke-width="2"/>${t(x+43,y+23,a[0],9,C.text,800)}${t(x+43,y+40,a[1],8,C.muted,500)}${t(x+173,y+31,`${a[2]} CR`,8,a[3],800,'end','IBM Plex Mono,Consolas,monospace')}`}).join('')}${button(24,847,382,'APPLY SELECTED FIX',C.blue)}${t(24,899,'ONLY THE ISOLATED LAB CONTAINER IS CHANGED',8,C.muted,700,'start','IBM Plex Mono,Consolas,monospace')}`,C.blue)
  },
  {
    id:'report', file:'07_match_report.svg', title:'Report — résumé du match', role:'REPORT', phase:'Match report', time:'10:00', credits:'', accent:C.blue, step:4, report:true,
    art:`${t(24,185,'MATCH REPORT',10,C.blueSoft,800,'start','IBM Plex Mono,Consolas,monospace')}${t(24,221,'Round 01  /  Room scan',25,C.text,800,'start','Space Grotesk,Inter,Arial,sans-serif')}${r(24,250,382,90,'#122238',14,'#30465f',1)}${t(45,281,'BLUE WINS',21,C.blue,850,'start','Space Grotesk,Inter,Arial,sans-serif')}${t(45,306,'HQ held until the timer ended',12,C.text,600)}${chip(311,273,74,'VICTORY',C.green,'#132a24')}${t(24,384,'EVENT TIMELINE',10,C.muted,800,'start','IBM Plex Mono,Consolas,monospace')}`,
    panel:`<g>${[
      ['00:30','Blue placed Router HQ','4/4 devices placed',C.blue],['01:14','Recon found the clock','AI recognition 92%',C.cyan],
      ['01:35','Firewall blocked worm path','No spread beyond camera',C.green],['02:01','Re-scan confirmed the fix','Open port closed',C.green],
    ].map((a,i)=>{const y=420+i*88;return `<circle cx="42" cy="${y+12}" r="7" fill="${a[3]}"/><path d="M42 ${y+19}V${y+78}" stroke="#314962" stroke-width="2"/>${r(61,y-5,345,72,'#112137',12,'#30465f',1)}${t(78,y+17,a[0],9,a[3],800,'start','IBM Plex Mono,Consolas,monospace')}${t(148,y+17,a[1],12,C.text,700)}${t(78,y+45,a[2],10,C.muted,500)}`}).join('')}${r(24,786,382,47,'#142338',11,'#30465f',1)}${t(42,807,'DEVICES',9,C.muted,700)}${t(42,825,'4 scanned  ·  1 repaired  ·  0 infected',11,C.text,700)}${button(24,846,382,'VIEW DEVICE DETAILS',C.blue)}</g>`
  },
  {
    id:'victory', file:'08_victory.svg', title:'Victory — Blue tient le HQ', role:'BLUE', phase:'Victory', time:'10:00', credits:'', accent:C.blue, step:4, report:true,
    art:`<circle cx="215" cy="280" r="118" fill="url(#glow-victory)" filter="url(#soft-victory)"/><circle cx="215" cy="280" r="84" fill="#102b45" stroke="${C.blue}" stroke-width="2"/><path d="M175 280L202 307L256 245" fill="none" stroke="${C.blueSoft}" stroke-width="12" stroke-linecap="round" stroke-linejoin="round"/>${t(215,424,'BLUE WINS',34,C.blue,850,'middle','Space Grotesk,Inter,Arial,sans-serif')}${t(215,456,'HQ held until the timer ended',14,C.text,600,'middle')}${t(215,495,'The firewall blocked the worm path.',12,C.muted,500,'middle')}${t(215,517,'The re-scan confirmed the gate was locked.',12,C.muted,500,'middle')}${r(40,567,350,92,'#122238',14,'#30465f',1)}${t(90,601,'HQ HEALTH',9,C.muted,700,'middle')}${t(90,630,'100%',22,C.green,800,'middle','IBM Plex Mono,Consolas,monospace')}${t(215,601,'DEVICES SAFE',9,C.muted,700,'middle')}${t(215,630,'4 / 4',22,C.blue,800,'middle','IBM Plex Mono,Consolas,monospace')}${t(340,601,'CREDITS',9,C.muted,700,'middle')}${t(340,630,'1',22,C.amber,800,'middle','IBM Plex Mono,Consolas,monospace')}`,
    panel:`${t(24,720,'MATCH COMPLETE',10,C.muted,800,'start','IBM Plex Mono,Consolas,monospace')}${r(24,743,382,58,'#122238',12,'#30465f',1)}${t(48,769,'Report saved',13,C.text,750)}${t(48,788,'All visible results match the lab re-scan.',10,C.muted,500)}${button(24,824,382,'OPEN MATCH REPORT',C.blue)}`
  },
  {
    id:'defeat', file:'09_defeat.svg', title:'Defeat — Red capture le HQ', role:'RED', phase:'Defeat', time:'10:00', credits:'', accent:C.red, step:4, report:true,
    art:`<circle cx="215" cy="280" r="118" fill="#ff6576" opacity=".13" filter="url(#soft-defeat)"/><circle cx="215" cy="280" r="84" fill="#351923" stroke="${C.red}" stroke-width="2"/><path d="M180 245L250 315M250 245L180 315" fill="none" stroke="#ff9aa5" stroke-width="12" stroke-linecap="round"/>${t(215,424,'RED WINS',34,C.red,850,'middle','Space Grotesk,Inter,Arial,sans-serif')}${t(215,456,'HQ captured before the timer ended',14,C.text,600,'middle')}${t(215,495,'Telnet remained open after the fix window.',12,C.muted,500,'middle')}${t(215,517,'The report shows the event that caused the loss.',12,C.muted,500,'middle')}${r(40,567,350,92,'#241b29',14,'#583441',1)}${t(90,601,'HQ HEALTH',9,C.muted,700,'middle')}${t(90,630,'0%',22,C.red,800,'middle','IBM Plex Mono,Consolas,monospace')}${t(215,601,'DEVICES LOST',9,C.muted,700,'middle')}${t(215,630,'2 / 4',22,C.red,800,'middle','IBM Plex Mono,Consolas,monospace')}${t(340,601,'EVENTS',9,C.muted,700,'middle')}${t(340,630,'6',22,C.amber,800,'middle','IBM Plex Mono,Consolas,monospace')}`,
    panel:`${t(24,720,'MATCH COMPLETE',10,C.muted,800,'start','IBM Plex Mono,Consolas,monospace')}${r(24,743,382,58,'#241b29',12,'#583441',1)}${t(48,769,'Report saved',13,C.text,750)}${t(48,788,'Review the attack and the re-scan timeline.',10,C.muted,500)}${button(24,824,382,'OPEN MATCH REPORT',C.red)}`
  }
];

const styleGuide = `<svg xmlns="http://www.w3.org/2000/svg" width="1600" height="1000" viewBox="0 0 1600 1000" role="img" aria-labelledby="title desc">
<title id="title">IoT Siege visual system</title><desc id="desc">Palette, type, status chips, card, button and low-poly AR art direction.</desc>
<defs><linearGradient id="back" x1="0" y1="0" x2="1" y2="1"><stop stop-color="#0e1d2e"/><stop offset="1" stop-color="#07111e"/></linearGradient></defs>
<rect width="1600" height="1000" fill="url(#back)"/>
<text x="72" y="86" fill="#39a7ff" font-family="IBM Plex Mono,Consolas,monospace" font-size="14" font-weight="700" letter-spacing="2">IOT SIEGE  /  VISUAL SYSTEM  /  MEMBER 04</text>
<text x="72" y="148" fill="#ecf3fb" font-family="Space Grotesk,Inter,Arial,sans-serif" font-size="42" font-weight="800">Real room. Tactical overlay.</text>
<text x="72" y="182" fill="#91a5bc" font-family="Inter,Segoe UI,Arial,sans-serif" font-size="17">Low-poly hardware anchored in a warm AR room, framed by a precise dark command interface.</text>
<rect x="72" y="222" width="1456" height="1" fill="#30465f"/>
<text x="72" y="270" fill="#ecf3fb" font-family="Space Grotesk,Inter,Arial,sans-serif" font-size="18" font-weight="750">COLOR TOKENS</text>
${[
  ['Canvas','#08111f'],['Panel','#101d2d'],['Raised','#18283c'],['Card','#20334a'],['Text','#ecf3fb'],['Muted','#91a5bc'],
  ['Blue / Defender','#39a7ff'],['Red / Attacker','#ff6576'],['Risk / Exposed','#ff6576'],['Risk / Review','#ffb84d'],['Risk / Safe','#4ed597'],['Recon / Ghost','#73e2ff'],
].map((a,i)=>{const x=72+(i%6)*243,y=292+Math.floor(i/6)*105;return `<rect x="${x}" y="${y}" width="218" height="56" rx="12" fill="${a[1]}" stroke="#415a73" stroke-width="1"/><text x="${x}" y="${y+79}" fill="#ecf3fb" font-family="Inter,Segoe UI,Arial,sans-serif" font-size="13" font-weight="700">${a[0]}</text><text x="${x+218}" y="${y+79}" fill="#91a5bc" font-family="IBM Plex Mono,Consolas,monospace" font-size="11" text-anchor="end">${a[1]}</text>`}).join('')}
<text x="72" y="525" fill="#ecf3fb" font-family="Space Grotesk,Inter,Arial,sans-serif" font-size="18" font-weight="750">TYPE + SIGNALS</text>
<text x="72" y="570" fill="#ecf3fb" font-family="Space Grotesk,Inter,Arial,sans-serif" font-size="28" font-weight="800">Space Grotesk  /  phase headings</text>
<text x="72" y="605" fill="#91a5bc" font-family="Inter,Segoe UI,Arial,sans-serif" font-size="17">Inter  /  body copy, cards and controls</text>
<text x="72" y="640" fill="#73e2ff" font-family="IBM Plex Mono,Consolas,monospace" font-size="16">IBM Plex Mono  /  IPs, ports, timers, scan values</text>
${chip(72,675,106,'EXPOSED','#ff6576','#351923')}${chip(194,675,101,'REVIEW','#ffb84d','#342719')}${chip(311,675,80,'SAFE','#4ed597','#142d24')}${chip(407,675,98,'GHOST','#73e2ff','#123042')}
<text x="72" y="765" fill="#ecf3fb" font-family="Space Grotesk,Inter,Arial,sans-serif" font-size="18" font-weight="750">COMPONENTS</text>
<rect x="72" y="790" width="395" height="132" rx="18" fill="#132338" stroke="#30465f"/><text x="96" y="826" fill="#91a5bc" font-family="IBM Plex Mono,Consolas,monospace" font-size="11">DEVICE  /  ROUTER  /  HQ</text><text x="96" y="859" fill="#ecf3fb" font-family="Inter,Segoe UI,Arial,sans-serif" font-size="18" font-weight="750">192.168.56.1</text>${chip(96,877,98,'23 TELNET','#ff6576','#351923')}${button(302,857,142,'LOCK GATE','#39a7ff')}
<text x="540" y="270" fill="#ecf3fb" font-family="Space Grotesk,Inter,Arial,sans-serif" font-size="18" font-weight="750">ICON STYLE</text>
<g fill="none" stroke="#a7dcff" stroke-width="3" stroke-linecap="round" stroke-linejoin="round"><circle cx="577" cy="328" r="18"/><path d="M577 317V339M566 328H588"/><path d="M633 343L651 310L669 343ZM645 333H657"/><rect x="696" y="311" width="38" height="34" rx="7"/><path d="M702 320H728M702 328H728M702 336H720"/><path d="M766 313Q784 304 802 313V340Q784 349 766 340Z"/><path d="M772 320Q784 314 796 320M772 330Q784 324 796 330"/></g>
<text x="577" y="377" fill="#91a5bc" font-family="Inter,Arial,sans-serif" font-size="11" text-anchor="middle">place</text><text x="651" y="377" fill="#91a5bc" font-family="Inter,Arial,sans-serif" font-size="11" text-anchor="middle">risk</text><text x="715" y="377" fill="#91a5bc" font-family="Inter,Arial,sans-serif" font-size="11" text-anchor="middle">scan</text><text x="784" y="377" fill="#91a5bc" font-family="Inter,Arial,sans-serif" font-size="11" text-anchor="middle">device</text>
<text x="540" y="445" fill="#ecf3fb" font-family="Space Grotesk,Inter,Arial,sans-serif" font-size="18" font-weight="750">3D ART DIRECTION</text>
<rect x="540" y="468" width="420" height="454" rx="18" fill="#132338" stroke="#30465f"/>
<path d="M560 742H940V898H560Z" fill="#d5cbb8"/><path d="M560 742L940 700V758L560 800Z" fill="#b8a88e"/>
<path d="M652 680L688 632H812L848 680V746H652Z" fill="#17283b" stroke="#536982" stroke-width="3"/><path d="M642 681L684 626H817L858 681Z" fill="#314960"/><rect x="667" y="690" width="44" height="52" rx="4" fill="#18283c" stroke="#ff6576" stroke-width="3"/><rect x="728" y="690" width="44" height="52" rx="4" fill="#18283c" stroke="#ffb84d" stroke-width="3"/><rect x="789" y="690" width="44" height="52" rx="4" fill="#18283c" stroke="#4ed597" stroke-width="3"/>
<path d="M815 634V575M818 579L866 591L818 605Z" fill="#39a7ff" stroke="#a7bfd7" stroke-width="3"/><circle cx="735" cy="742" r="86" fill="none" stroke="#73e2ff" stroke-width="2" stroke-dasharray="6 8" opacity=".85"/><text x="750" y="513" fill="#91a5bc" font-family="Inter,Arial,sans-serif" font-size="13" text-anchor="middle">Strong silhouette · readable gates · separate status flag</text>
<text x="1000" y="270" fill="#ecf3fb" font-family="Space Grotesk,Inter,Arial,sans-serif" font-size="18" font-weight="750">SCREEN INVENTORY</text>
${['01  Build / place device','02  Hide / choose object','03  Device inspector / gate details','04  Recon / ghost reveal','05  Battle / attack cards','06  Defend / fixes + firewall','07  Match report / event timeline','08  Victory','09  Defeat'].map((s,i)=>`<rect x="1000" y="294" width="528" height="52" rx="11" fill="${i%2?'#101d2d':'#132338'}"/><text x="1020" y="326" fill="#ecf3fb" font-family="Inter,Segoe UI,Arial,sans-serif" font-size="14" font-weight="600">${s}</text>`).join('')}
<text x="1000" y="816" fill="#91a5bc" font-family="Inter,Segoe UI,Arial,sans-serif" font-size="13">AR room: warm neutral surfaces, minimal furniture contrast.</text><text x="1000" y="842" fill="#91a5bc" font-family="Inter,Segoe UI,Arial,sans-serif" font-size="13">HUD: dark translucent panels, 44 px controls, clear status labels.</text><text x="1000" y="868" fill="#91a5bc" font-family="Inter,Segoe UI,Arial,sans-serif" font-size="13">Risk uses color + text; every card shows cost and real condition.</text>
<text x="72" y="968" fill="#70869e" font-family="IBM Plex Mono,Consolas,monospace" font-size="10">VISUALS ONLY  /  ATTACKS ARE NON-FUNCTIONAL ANIMATIONS  /  MATCH STATE AND REAL FIXES COME FROM THE GAME SERVER</text>
</svg>`;

const guide = [
  ['01_build.svg','Build','Deploy the four device types. One shared-room anchor, clear placement affordance, credits and build timer.'],
  ['02_hide.svg','Hide','Show the clock and potted plant hiding spots with AI recognition confidence.'],
  ['03_device_inspector.svg','Device inspector','Show port, service, version/CVE fields and risk state when a gate is tapped.'],
  ['04_recon.svg','Recon','Ghost marker, radar rings and scout-drone status; the AI reveal is a visual state.'],
  ['05_attack_cards.svg','Battle / attack cards','Card costs and conditions are explicit; unavailable Sapper is visually locked.'],
  ['06_defenses.svg','Battle / defenses','Firewall blocks only the depicted path; repair options show credit costs.'],
  ['07_match_report.svg','Match report','Timeline, device count and re-scan outcome.'],
  ['08_victory.svg','Victory','Blue held HQ, results and report affordance.'],
  ['09_defeat.svg','Defeat','Red captured HQ, results and report affordance.'],
];

for (const s of screens) fs.writeFileSync(path.join(OUT, s.file), s.screen ? s.screen : screen(s), 'utf8');
fs.writeFileSync(path.join(OUT, '00_visual_system.svg'), styleGuide, 'utf8');
fs.writeFileSync(path.join(OUT, 'README.md'), `# IoT Siege — UI look (Member 4)\n\nThese are editable SVG artboards for Figma import. They define the visual layer only; Member 5 owns game state, controls, timers, cards and server connectivity.\n\n## Artboards\n\n${guide.map(([file,name,desc])=>`- **${name}** — [${file}](./${file}): ${desc}`).join('\n')}\n\n- **Visual system** — [00_visual_system.svg](./00_visual_system.svg)\n- **Gallery** — [preview.html](./preview.html)\n\n## Visual rules\n\n- Dark navy game chrome over a warm, legible AR room; blue is Defender, red is Attacker.\n- Risk always combines color and a written state: exposed (red), review (amber), safe (green), ghost (cyan).\n- Headings: Space Grotesk; interface: Inter; ports/IPs/timers: IBM Plex Mono. Use Segoe UI and Consolas fallbacks.\n- Keep controls at least 44 px high, use 12 px minimum for primary labels, reserve monospace for measured data.\n- Attack illustrations are presentation only. The security engine and re-scan provide actual results.\n\n## Figma\n\nImport each SVG as a separate frame. Typography uses local font stacks; replace with the same named fonts if the Figma file renders a fallback. All screen assets use a 430 × 932 mobile artboard.\n`, 'utf8');
fs.writeFileSync(path.join(OUT, 'preview.html'), `<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>IoT Siege — Member 4 UI</title><style>body{margin:0;background:#08111f;color:#ecf3fb;font:14px Inter,Segoe UI,sans-serif;padding:32px}header{max-width:1400px;margin:0 auto 24px}h1{font:700 28px 'Space Grotesk',Inter,sans-serif;margin:0 0 8px}p{color:#91a5bc;margin:0}.grid{max-width:1400px;margin:auto;display:grid;grid-template-columns:repeat(auto-fit,minmax(230px,1fr));gap:22px}.card{background:#101d2d;border:1px solid #30465f;border-radius:16px;padding:12px;box-shadow:0 8px 28px #0004}.card img{display:block;width:100%;height:auto;border-radius:10px}.label{padding:10px 3px 2px;color:#91a5bc;font-size:12px}</style><header><h1>IoT Siege / Member 04</h1><p>3D + UI look · Figma-ready SVG artboards · visuals only</p></header><main class="grid">${guide.map(([file,name])=>`<article class="card"><img src="${file}" alt="${name}"><div class="label">${name}</div></article>`).join('')}<article class="card"><img src="00_visual_system.svg" alt="Visual system"><div class="label">Visual system</div></article></main></html>`, 'utf8');
console.log(`Wrote ${screens.length} screen artboards and the visual system to ${OUT}`);
