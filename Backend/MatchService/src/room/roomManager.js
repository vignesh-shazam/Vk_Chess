/**
 * RoomManager — global registry of active RoomSessions.
 * Maps roomCode → RoomSession and userId → roomId.
 */

const { randomUUID }  = require('crypto');
const { RoomSession } = require('./roomSession');

class RoomManager {
  constructor() {
    this._rooms       = new Map(); // roomId → RoomSession
    this._codeIndex   = new Map(); // roomCode → roomId
    this._playerRoom  = new Map(); // userId → roomId
  }

  createRoom(hostWs, hostId, hostUsername, timeControl, colorChoice) {
    // A player can only be in one room
    this.leaveCurrentRoom(hostId, null);

    const roomId  = randomUUID();
    const session = new RoomSession(roomId, hostWs, hostId, hostUsername, timeControl, colorChoice);

    this._rooms.set(roomId, session);
    this._codeIndex.set(session.roomCode, roomId);
    this._playerRoom.set(hostId, roomId);

    return session;
  }

  joinRoom(guestWs, guestId, guestUsername, roomCode) {
    const roomId  = this._codeIndex.get(roomCode.toUpperCase());
    if (!roomId) {
      const { safeSend } = require('../utils');
      safeSend(guestWs, { type: 'room_error', code: 'invalid_code', message: 'Room not found' });
      return null;
    }

    const session = this._rooms.get(roomId);
    if (!session) return null;

    const ok = session.join(guestWs, guestId, guestUsername);
    if (ok) this._playerRoom.set(guestId, roomId);
    return ok ? session : null;
  }

  leaveCurrentRoom(userId, sessions) {
    const roomId = this._playerRoom.get(userId);
    if (!roomId) return;

    const session = this._rooms.get(roomId);
    if (session) {
      const result = session.leave(userId);
      if (result === 'host_left') this._removeRoom(roomId);
    }
    this._playerRoom.delete(userId);
  }

  getRoomForPlayer(userId) {
    const roomId = this._playerRoom.get(userId);
    return roomId ? this._rooms.get(roomId) ?? null : null;
  }

  getRoomById(roomId) {
    return this._rooms.get(roomId) ?? null;
  }

  _removeRoom(roomId) {
    const session = this._rooms.get(roomId);
    if (session) this._codeIndex.delete(session.roomCode);
    this._rooms.delete(roomId);
  }
}

module.exports = { RoomManager };
