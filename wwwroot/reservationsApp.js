(function () {
    "use strict";

    angular.module("adminApp")
        .controller("ReservationsCtrl", ReservationsCtrl);

    ReservationsCtrl.$inject = ["$http", "$rootScope"];
    function ReservationsCtrl($http, $rootScope) {
        var vm = this;
        var API = "/api/reservationsapi";
        var CLIENTS_API = "/api/clientsapi";
        var PHONES_API = "/api/phonenumbersapi";
        var loadingRequestId = 0;

        vm.reservations = [];
        vm.clients = [];
        vm.phoneNumbers = [];
        vm.loading = true;
        
        vm.clientFilter = null;
        vm.phoneFilter = null;
        vm.dashboardFilter = null;
        vm.dashboardFilterLabel = "";

        // -------- 1. DEFINE ALL FUNCTIONS FIRST --------

        vm.loadAll = function () {
            var requestId = ++loadingRequestId;
            vm.loading = true;
            $http.get(API + "/GetAllReservations")
                .then(function (res) {
                    vm.reservations = res.data;
                })
                .catch(function (err) {
                    console.error("GetAllReservations failed:", err);
                })
                .finally(function () {
                    if (requestId === loadingRequestId) {
                        vm.loading = false;
                    }
                });
        };

        vm.loadClients = function () {
            $http.get(CLIENTS_API + "/GetAllClients")
                .then(function (res) { vm.clients = res.data; })
                .catch(function (err) { console.error("Load clients failed:", err); });
        };

        vm.loadPhoneNumbers = function () {
            $http.get(PHONES_API + "/GetAllPhoneNumbers")
                .then(function (res) { vm.phoneNumbers = res.data; })
                .catch(function (err) { console.error("Load phones failed:", err); });
        };

        vm.filterGrid = function () {
            var requestId = ++loadingRequestId;
            vm.loading = true;
            $http.get(API + "/GetFilteredReservations", {
                params: {
                    clientId: vm.clientFilter,
                    phoneNumberId: vm.phoneFilter
                }
            })
            .then(function (res) {
                vm.reservations = res.data;
            })
            .catch(function (err) {
                console.error("GetFilteredReservations failed:", err);
            })
            .finally(function () {
                if (requestId === loadingRequestId) {
                    vm.loading = false;
                }
            });
        };

        vm.clientName = function (clientId) {
            var id = parseInt(clientId, 10);
            var c = vm.clients.find(function (x) { return x.id === id; });
            return c ? c.name : "(unknown)";
        };

        vm.phoneNumber = function (phoneNumberId) {
            var id = parseInt(phoneNumberId, 10);
            var p = vm.phoneNumbers.find(function (x) { return x.id === id; });
            return p ? p.number : "(unknown)";
        };

        vm.isActive = function (reservation) {
            return reservation.eed == null;
        };

        vm.matchesDashboardFilter = function (reservation) {
            if (!vm.dashboardFilter) {
                return true;
            }

            if (vm.dashboardFilter.type === "active") {
                return reservation.eed == null && new Date(reservation.bed) <= new Date();
            }

            if (vm.dashboardFilter.type === "period") {
                var beginDate = new Date(reservation.bed);
                return !isNaN(beginDate.getTime()) &&
                    (!vm.dashboardFilter.start || beginDate >= vm.dashboardFilter.start) &&
                    (!vm.dashboardFilter.end || beginDate <= vm.dashboardFilter.end);
            }

            return true;
        };

        vm.hasVisibleReservations = function () {
            return vm.reservations.some(vm.matchesDashboardFilter);
        };

        vm.clearDashboardFilter = function () {
            vm.dashboardFilter = null;
            vm.dashboardFilterLabel = "";
        };

        // -------- 2. LISTEN FOR CHANGES --------
        $rootScope.$on("dashboardQuickInsight", function (event, insight) {
            if (!insight || (insight.type !== "active" && insight.type !== "period")) {
                return;
            }

            vm.clientFilter = null;
            vm.phoneFilter = null;
            vm.dashboardFilter = insight;
            vm.dashboardFilterLabel = insight.type === "active"
                ? "Active reservations"
                : "Reservations in the selected time range";
            vm.loadAll();
        });

        $rootScope.$on("reservationChanged", function () {
            vm.loadClients();      // Now it exists!
            vm.loadPhoneNumbers(); // Now it exists!
            vm.loadAll();          
        });

        // -------- 3. INITIAL LOAD (LAST) --------
        vm.loadClients();
        vm.loadPhoneNumbers();
        vm.loadAll();
    }
})();
