// The whole game in one picture, cut out of paper: fight, his mask is yours, a stronger team, the next stage, and round again.
'use strict';
function picture(){
 const im=(k,cx,base,h,rot=0,extra='')=>{const w=h*1.18;return `<image href="${`/art/${k}.webp`}" x="${cx-w/2}" y="${base-h}" width="${w}" height="${h}" preserveAspectRatio="xMidYMax meet" filter="url(#s2)" ${rot?`transform="rotate(${rot} ${cx} ${base-h/2})"`:''} ${extra}/>`};
 const star=(x,y,r,f='#f2b52e',pts=5,inn=.48,rot=0)=>{let p='';for(let i=0;i<pts*2;i++){const a=Math.PI*i/pts-Math.PI/2+rot,q=i%2?r*inn:r;p+=`${(x+q*Math.cos(a)).toFixed(1)},${(y+q*Math.sin(a)).toFixed(1)} `}return `<polygon points="${p}" fill="${f}" stroke="${f}" stroke-width="${r*.12}" stroke-linejoin="round"/>`};
 const tree=(x,y,s,c1,c2)=>`<g transform="translate(${x} ${y}) scale(${s})" filter="url(#s1)"><rect x="-5" y="-22" width="10" height="26" rx="2" fill="#8a6238"/><path d="M0 -118Q34 -66 38 -26Q0 -12 -38 -26Q-34 -66 0 -118Z" fill="${c1}"/><path d="M0 -118Q34 -66 38 -26Q18 -18 0 -18Z" fill="${c2}"/></g>`;
 const chev=(x,y,rot,s=1)=>`<path d="M-15 -17L13 0L-15 17L-6 0Z" fill="#b98b4c" stroke="#b98b4c" stroke-width="4" stroke-linejoin="round" transform="translate(${x} ${y}) rotate(${rot}) scale(${s})"/>`;
 const label=(x,y,w,t,rot)=>`<g transform="rotate(${rot} ${x} ${y})"><path d="M${x-w/2} ${y-29}L${x+w/2-3} ${y-31}L${x+w/2} ${y+22}L${x-w/2+4} ${y+24}Z" fill="#fff4dc" stroke="#fff4dc" stroke-width="7" stroke-linejoin="round" filter="url(#s1)"/><text x="${x}" y="${y+8}">${t}</text></g>`;
 const B=48,row=[['stone',1],['fire',3],['ranger',2],['stone',1]];
 let bx=112,blocks='';
 for(const [k,c] of row){const f={fire:'#ff956b',ranger:'#62dcff',stone:'#c3b28f'}[k],up=c===3?10:0;
  blocks+=`<g filter="url(#s1)"><rect x="${bx}" y="${634-up}" width="${B*c}" height="${B}" rx="9" fill="${f}"/>${Array.from({length:c-1},(_,i)=>`<rect x="${bx+B*(i+1)-1.500}" y="${640-up}" width="3" height="${B-12}" rx="1.500" fill="#fff4dc" opacity=".75"/>`).join('')}</g>`;bx+=B*c+7}
 return `<svg class="loop" viewBox="0 0 1680 790" role="img" aria-label="Fight, his mask is yours, the team gets stronger, the next stage, and round again">
 <defs>
 <filter id="s1" x="-30%" y="-30%" width="160%" height="170%"><feDropShadow dx="0" dy="3" stdDeviation="3.500" flood-color="#5c3a14" flood-opacity=".32"/></filter>
 <filter id="s2" x="-20%" y="-20%" width="140%" height="150%"><feDropShadow dx="0" dy="6" stdDeviation="5" flood-color="#4a2e10" flood-opacity=".4"/></filter>
 <filter id="s3" x="-5%" y="-15%" width="110%" height="140%"><feDropShadow dx="0" dy="-2" stdDeviation="7" flood-color="#5c3a14" flood-opacity=".26"/></filter>
 </defs>
 <rect width="1680" height="790" fill="#fbe6bd"/>
 <circle cx="452" cy="128" r="74" fill="#fff6e0" filter="url(#s1)"/>
 <g fill="#fff9ec" filter="url(#s1)"><path d="M800 92q4 -26 32 -24q14 -30 46 -20q26 -14 42 12q30 -2 30 32z"/><path d="M118 98q2 -20 26 -20q14 -24 40 -14q26 -6 32 16q22 0 22 18z"/></g>
 <path d="M1010 300L1130 150L1190 206L1296 78L1384 176L1452 118L1580 232L1680 176V400H1010Z" fill="#c3d6db" stroke="#c3d6db" stroke-width="10" stroke-linejoin="round" filter="url(#s3)"/>
 <path d="M1296 78L1340 127L1316 142L1294 128L1268 146L1250 133ZM1130 150L1156 175L1130 186L1106 180ZM1452 118L1486 148L1456 162L1424 142Z" fill="#f4fafa" stroke="#f4fafa" stroke-width="6" stroke-linejoin="round"/>
 <path d="M560 300Q700 128 850 176Q960 208 1080 170Q1200 140 1300 214Q1420 260 1680 236V420H560Z" fill="#c9bfa8" filter="url(#s3)"/>
 <path d="M0 176Q150 110 300 172Q430 226 560 176Q700 134 830 208Q900 240 1000 250V430H0Z" fill="#b9c78c" filter="url(#s3)"/>
 ${tree(92,196,.62,'#7f9f5e','#6f9052')}${tree(142,186,.8,'#8bab66','#789a58')}${tree(204,192,.6,'#7f9f5e','#6f9052')}${tree(626,206,.56,'#7f9f5e','#6f9052')}${tree(664,204,.72,'#8bab66','#789a58')}
 <path d="M0 246Q420 196 840 210Q1260 196 1680 250V790H0Z" fill="#a8bb79" filter="url(#s3)"/>
 <path fill-rule="evenodd" d="M50 440A790 215 0 0 1 1630 440A790 215 0 0 1 50 440ZM148 420A692 152 0 0 0 1532 420A692 152 0 0 0 148 420Z" fill="#f0d5a4" filter="url(#s1)"/>
 ${chev(1130,257,186,.72)}${chev(560,256,174,.72)}${chev(1560,372,247,.85)}${chev(116,378,113,.85)}
 ${label(840,252,192,'and again',0)}
 ${tree(960,424,.8,'#87a761','#749553')}${tree(1290,424,.9,'#87a761','#749553')}${tree(1336,436,.68,'#7b9b58','#6a8b4b')}${tree(590,420,.72,'#7b9b58','#6a8b4b')}
 ${im('ranger',118,566,146)}${im('stone',312,584,162)}${im('fire',218,602,162)}
 ${star(404,506,50,'#f08a3c',9,.6)}${star(404,506,27,'#ffe08a',9,.6,.3)}
 ${im('thorn',514,612,184,5)}
 <path d="M98 624L476 620L480 692L102 696Z" fill="#fff4dc" stroke="#fff4dc" stroke-width="10" stroke-linejoin="round" filter="url(#s2)"/>${blocks}
 ${chev(646,612,3)}
 <g filter="url(#s1)">${star(800,520,150,'#f7d58a',12,.72)}</g>${star(800,520,112,'#ffe9b4',12,.76,.26)}
 ${im('thorn',800,624,206,-6)}
 ${chev(950,617,-3)}
 ${im('stone',1050,626,186)}${im('thorn',1290,622,182)}${im('fire',1170,644,216)}
 <g filter="url(#s1)">${star(1114,392,24)}${star(1170,374,32)}${star(1226,392,24)}</g>
 ${chev(1408,588,-15)}
 <path d="M1432 588Q1450 520 1512 516Q1584 518 1606 578Q1520 612 1432 588Z" fill="#8fa964" stroke="#8fa964" stroke-width="8" stroke-linejoin="round" filter="url(#s1)"/>
 <g filter="url(#s2)"><path d="M1506 300L1518 300L1521 540L1504 540Z" fill="#8a6238"/><path d="M1518 306Q1562 290 1600 312Q1622 322 1642 310L1622 358L1640 408Q1610 420 1584 406Q1552 390 1519 406Z" fill="#d8482f"/></g>
 <g filter="url(#s1)">${star(1570,356,25,'#ffe08a')}</g>
 <path d="M0 704Q90 676 170 726Q260 760 330 790H0ZM1680 660Q1590 668 1540 722Q1500 760 1440 790H1680Z" fill="#8fa964" filter="url(#s3)"/>
 ${tree(1634,742,1.05,'#7b9b58','#6a8b4b')}
 ${label(289,746,136,'Fight',-1)}${label(806,722,318,'His mask is yours',.8)}${label(1172,706,296,'A stronger team',-.8)}${label(1486,664,264,'The next stage',-3)}
 </svg>`;
}
document.getElementById('loop').innerHTML = picture();
