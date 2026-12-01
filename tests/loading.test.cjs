const fs = require('fs');
const path = require('path');
const vm = require('vm');
const assert = require('assert');
const tick = () => new Promise(resolve => setImmediate(resolve));

async function check(file, name, fail = false) {
    const controllers = {}, requests = [], timers = [];
    const module = { controller(name, fn) { controllers[name] = fn; return this; } };
    vm.runInNewContext(fs.readFileSync(path.join(__dirname, '..', 'wwwroot', file), 'utf8'), {
        angular: { module() { return module; } }, console: { error() {} }
    });
    const http = { get(url) {
        return new Promise((resolve, reject) => requests.push({ url, resolve, reject }));
    } };
    const services = {
        $http: http, $uibModal: {}, $rootScope: { $on() {} },
        $q: { all: values => Promise.all(values) },
        $timeout: (fn, delay) => timers.push({ fn, delay }), $window: {}
    };
    const controller = controllers[name], instance = {};
    controller.apply(instance, Array.from(controller.$inject, key => services[key]));
    assert.equal(instance.loading, true, name + ' stays loading while requests are pending');
    if (name === 'ClientsCtrl') assert.equal(requests.length, 3, 'Client requests start concurrently');
    for (const request of requests) {
        if (fail) request.reject(new Error('offline'));
        else request.resolve({ data: request.url.includes('GetDashboardSummary') ? {
            totalDevices: 1, totalClients: 2, activeReservations: 3
        } : [] });
    }
    await tick();
    assert.equal(instance.loading, false, name + ' clears loading without waiting for timers');
    if (name === 'DashboardCtrl') assert.equal(instance.analyticsLoading, false);
    assert(timers.every(timer => timer.delay <= 100), 'No artificial skeleton hold');
}

(async () => {
    for (const [file, name] of [
        ['dashboardApp.js', 'DashboardCtrl'], ['devicesApp.js', 'DevicesCtrl'],
        ['clientsApp.js', 'ClientsCtrl'], ['phoneNumbersApp.js', 'PhoneNumbersCtrl'],
        ['reservationsApp.js', 'ReservationsCtrl']
    ]) {
        await check(file, name);
        await check(file, name, true);
    }
    console.log('PASS: all five pages clear skeletons immediately on success and failure; client requests run concurrently.');
})().catch(error => { console.error(error); process.exitCode = 1; });
