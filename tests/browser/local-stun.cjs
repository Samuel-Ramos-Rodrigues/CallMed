// Serviço de descoberta usado apenas pelo teste WebRTC entre dois navegadores locais.
// Responde ao Binding Request IPv4 (RFC 8489) com o endereço observado no loopback.
const {createSocket} = require('node:dgram');

async function openLocalStun() {
  const socket = createSocket('udp4');
  const cookie = 0x2112a442;
  socket.on('message', (request, remote) => {
    if (remote.address !== '127.0.0.1' || request.length < 20 ||
        request.readUInt16BE(0) !== 1 || request.readUInt32BE(4) !== cookie) return;
    const reply = Buffer.alloc(32);
    reply.writeUInt16BE(0x0101);
    reply.writeUInt16BE(12, 2);
    request.copy(reply, 4, 4, 20);
    reply.writeUInt16BE(0x0020, 20);
    reply.writeUInt16BE(8, 22);
    reply[25] = 1;
    reply.writeUInt16BE(remote.port ^ (cookie >>> 16), 26);
    reply.writeUInt32BE((0x7f000001 ^ cookie) >>> 0, 28);
    socket.send(reply, remote.port, remote.address);
  });
  await new Promise((resolve, reject) => {
    socket.once('error', reject);
    socket.bind(0, '127.0.0.1', resolve);
  });
  return socket;
}
module.exports = {openLocalStun};
