// Faux téléphone pour tester sans mobile : node faux-telephone.js [NOM] [secondes]
// Il rejoint la partie ouverte, court à droite, saute toutes les secondes, puis s'en va.
import WebSocket from 'ws';
const name = process.argv[2] || 'TST', secs = +(process.argv[3] || 6);
const ws = new WebSocket(`ws://localhost:${process.env.PORT || 8080}/ws?name=${name}`);
ws.on('message', d => console.log('reçu', d.toString()));
ws.on('open', () => {
  console.log('connecté'); let t = 0;
  const it = setInterval(() => {
    t += 0.1; const jump = (t % 1) < 0.25 ? 1 : 0;
    ws.send(JSON.stringify({ t: 'in', x: 1, y: 0, b: jump }));
    if (t > secs) { clearInterval(it); ws.send(JSON.stringify({ t: 'in', x: 0, y: 0, b: 0 })); setTimeout(() => ws.close(), 200); }
  }, 100);
});
ws.on('close', () => console.log('déconnecté'));
ws.on('error', e => console.log('erreur', e.message));
