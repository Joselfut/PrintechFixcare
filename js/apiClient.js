(function (global) {
  'use strict';

  var STORAGE_KEY = 'printech_fixcare_incidents_v1';
  var DEFAULT_API_BASE = ['http:', '', 'localhost:5000', 'api'].join('/');

  function getBaseUrl() {
    var configured = global.PRINTECH_API_URL;
    if (typeof configured === 'string' && configured.trim().length > 0) {
      return configured.trim().replace(/\/+$/, '');
    }
    return DEFAULT_API_BASE;
  }

  function readLocalIncidents() {
    try {
      var raw = global.localStorage.getItem(STORAGE_KEY);
      if (!raw) return [];
      var parsed = JSON.parse(raw);
      return Array.isArray(parsed) ? parsed : [];
    } catch (_err) {
      return [];
    }
  }

  function writeLocalIncidents(items) {
    try {
      global.localStorage.setItem(STORAGE_KEY, JSON.stringify(Array.isArray(items) ? items : []));
    } catch (_err) {
      // Ignore storage quota or private browsing errors
    }
  }

  async function requestJson(path, options) {
    var response = await global.fetch(getBaseUrl() + path, Object.assign({
      headers: {
        'Content-Type': 'application/json',
        'Accept': 'application/json'
      }
    }, options || {}));

    if (!response.ok) {
      throw new Error('API request failed with status ' + response.status);
    }

    if (response.status === 204 || response.status === 202) {
      return null;
    }

    return response.json();
  }

  async function loadIncidents(filters) {
    var params = new URLSearchParams();
    if (filters && filters.q) {
      params.set('q', String(filters.q));
    }
    if (filters && filters.categoria) {
      params.set('categoria', String(filters.categoria));
    }
    var query = params.toString();
    var path = '/incidencias' + (query ? '?' + query : '');

    try {
      var data = await requestJson(path, { method: 'GET' });
      if (Array.isArray(data) && !query) {
        writeLocalIncidents(data);
      }
      return data;
    } catch (_err) {
      var local = readLocalIncidents();
      if (!filters) return local;
      var qLower = filters.q ? String(filters.q).trim().toLowerCase() : '';
      var catLower = filters.categoria ? String(filters.categoria).trim().toLowerCase() : '';
      return local.filter(function (item) {
        var matchesCategory = !catLower || String(item.category || item.categoria || '').toLowerCase() === catLower;
        if (!matchesCategory) return false;
        if (!qLower) return true;
        return [item.id, item.model, item.code, item.category, item.cause]
          .some(function (field) { return String(field || '').toLowerCase().indexOf(qLower) !== -1; });
      });
    }
  }

  async function saveIncident(incident) {
    try {
      var created = await requestJson('/incidencias', {
        method: 'POST',
        body: JSON.stringify(incident)
      });
      var current = readLocalIncidents();
      writeLocalIncidents([created].concat(current.filter(function (item) { return item.id !== created.id; })));
      return created;
    } catch (_err) {
      var fallback = Object.assign({}, incident, {
        id: incident && incident.id ? incident.id : 'INC-' + Date.now(),
        updatedAt: new Date().toISOString()
      });
      var list = readLocalIncidents();
      writeLocalIncidents([fallback].concat(list.filter(function (item) { return item.id !== fallback.id; })));
      return fallback;
    }
  }

  async function updateIncident(id, incident) {
    var encodedId = encodeURIComponent(String(id));
    try {
      var updated = await requestJson('/incidencias/' + encodedId, {
        method: 'PUT',
        body: JSON.stringify(incident)
      });
      var current = readLocalIncidents();
      writeLocalIncidents(current.map(function (item) { return item.id === id ? updated : item; }));
      return updated;
    } catch (_err) {
      var fallback = Object.assign({}, incident, {
        id: String(id),
        updatedAt: new Date().toISOString()
      });
      var list = readLocalIncidents();
      var replaced = false;
      var nextList = list.map(function (item) {
        if (item.id === id) {
          replaced = true;
          return fallback;
        }
        return item;
      });
      writeLocalIncidents(replaced ? nextList : [fallback].concat(nextList));
      return fallback;
    }
  }

  async function deleteIncident(id) {
    var encodedId = encodeURIComponent(String(id));
    try {
      await requestJson('/incidencias/' + encodedId, { method: 'DELETE' });
      writeLocalIncidents(readLocalIncidents().filter(function (item) { return item.id !== id; }));
      return true;
    } catch (_err) {
      writeLocalIncidents(readLocalIncidents().filter(function (item) { return item.id !== id; }));
      return false;
    }
  }

  async function logQuery(payload) {
    try {
      await requestJson('/consultas', {
        method: 'POST',
        body: JSON.stringify(payload || {})
      });
      return true;
    } catch (_err) {
      return false;
    }
  }

  global.PrintechApi = {
    getBaseUrl: getBaseUrl,
    loadIncidents: loadIncidents,
    saveIncident: saveIncident,
    updateIncident: updateIncident,
    deleteIncident: deleteIncident,
    logQuery: logQuery
  };
})(window);
