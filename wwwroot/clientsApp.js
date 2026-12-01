(function () {
    "use strict";

    angular.module("adminApp")
        .controller("ClientsCtrl", ClientsCtrl)
        .controller("ClientModalCtrl", ClientModalCtrl)
        .controller("ReserveModalCtrl", ReserveModalCtrl)
        .controller("UnreserveModalCtrl", UnreserveModalCtrl);

    // =========================================================
    // Main Clients Controller
    // =========================================================
    ClientsCtrl.$inject = ["$http", "$uibModal", "$rootScope", "$q"];
    function ClientsCtrl($http, $uibModal, $rootScope, $q) {
        var vm = this;
        var API = "/api/clientsapi";
        var loadingRequestId = 0;

        vm.clients = [];
        vm.loading = true;
        vm.nameFilter = "";
        vm.typeFilter = null;   
        
        vm.reservations = [];      
        vm.allPhones = [];
        vm.reservedPhonesByClient = {};
        vm.availablePhones = [];   
        vm.reserveData = {};       

        vm.clientTypes = [
            { value: 0, label: "Individual" },
            { value: 1, label: "Organization" }
        ];

          

       
        vm.getReservedPhones = function (clientId) {
            return vm.reservedPhonesByClient[clientId] || [];
        };

        function rebuildReservedPhones() {
            var phonesById = {};
            vm.allPhones.forEach(function (phone) {
                phonesById[phone.id] = phone.number;
            });

            var reservedByClient = {};
            vm.reservations.forEach(function (reservation) {
                if (reservation.eed != null ||
                    !Object.prototype.hasOwnProperty.call(phonesById, reservation.phoneNumberId)) return;
                if (!reservedByClient[reservation.clientId]) {
                    reservedByClient[reservation.clientId] = [];
                }
                reservedByClient[reservation.clientId].push(phonesById[reservation.phoneNumberId]);
            });
            vm.reservedPhonesByClient = reservedByClient;
        }

        vm.loadAll = function () {
            var requestId = ++loadingRequestId;
            vm.loading = true;
            $q.all([
                $http.get(API + "/GetAllClients"),
                $http.get("/api/reservationsapi/GetAllReservations"),
                $http.get("/api/phonenumbersapi/GetAllPhoneNumbers")
            ])
                .then(function (responses) {
                    if (requestId !== loadingRequestId) return;
                    vm.clients = responses[0].data;
                    vm.reservations = responses[1].data;
                    vm.allPhones = responses[2].data;
                    rebuildReservedPhones();
                })
                .catch(function (err) {
                    console.error("Load failed:", err);
                })
                .finally(function () {
                    if (requestId === loadingRequestId) {
                        vm.loading = false;
                    }
                });
        };

             

        vm.filterGrid = function () {
            var requestId = ++loadingRequestId;
            vm.loading = true;
            $http.get(API + "/GetFilteredClients", {
                params: { name: vm.nameFilter || "", type: vm.typeFilter }
            })
            .then(function (res) { vm.clients = res.data; })
            .finally(function () {
                if (requestId === loadingRequestId) {
                    vm.loading = false;
                }
            });
        };

        vm.isEditMode = false;
        vm.modalTitle = "";
        vm.modalClient = {};

        vm.openAddModal = function () {
            vm.isEditMode = false;
            vm.modalTitle = "Add Client";
            vm.modalClient = { id: null, name: "", type: 0, birthDate: null };
            openModal();
        };

        vm.openEditModal = function (client) {
            vm.isEditMode = true;
            vm.modalTitle = "Edit Client";
            vm.modalClient = angular.copy(client);
            
            // Convert the date string to a Date object for the input
            if (vm.modalClient.birthDate) {
                vm.modalClient.birthDate = new Date(vm.modalClient.birthDate);
            }

            if (vm.modalClient.type != null) {
                vm.modalClient.type = parseInt(vm.modalClient.type, 10);
            }
            openModal();
        };

        function openModal() {
            var modalInstance = $uibModal.open({
                templateUrl: "clientModal.html",
                controller: "ClientModalCtrl as vm",
                resolve: {
                    client: function () { return vm.modalClient; },
                    isEdit: function () { return vm.isEditMode; },
                    types: function () { return vm.clientTypes; }
                }
            });

            modalInstance.result.then(function (result) {
                if (!result || result.action !== "save") return;

                // Format the date safely for the API
                var safeDate = null;
                if (result.client.birthDate) {
                    var d = new Date(result.client.birthDate);
                    safeDate = d.getFullYear() + "-" +
                        ("0" + (d.getMonth() + 1)).slice(-2) + "-" +
                        ("0" + d.getDate()).slice(-2);
                }

                var payload = {
                    id: result.client.id || 0,
                    name: result.client.name,
                    type: result.client.type,
                    birthDate: safeDate
                };

                if (vm.isEditMode) {
                    $http.put(API + "/UpdateClient/" + result.client.id, payload)
                        .then(refresh);
                } else {
                    $http.post(API + "/AddClient", payload)
                        .then(refresh);
                }
            });

            function refresh() {
                if (vm.nameFilter || vm.typeFilter != null) vm.filterGrid();
                else vm.loadAll();
                $rootScope.$broadcast("reservationChanged");
            }
        }

        vm.deleteClient = function (client) {
            if (!confirm("Are you sure you want to delete " + client.name + "?\nTheir active reservations will be ended.")) return;
            $http.delete("/api/clientsapi/DeleteClient/" + client.id)
                .then(function () {
                    vm.loadAll();
                    $rootScope.$broadcast("reservationChanged");
                })
                .catch(function (err) {
                    console.error("DeleteClient failed:", err);
                });
        };

        // -------- Reserve --------
        vm.openReserveModal = function (client) {
            vm.reserveData = { clientId: client.id, clientName: client.name, phoneNumberId: null, bed: new Date() };
            
            $http.get("/api/phonenumbersapi/GetAllPhoneNumbers").then(function (res) {
                var allPhones = res.data;
                $http.get("/api/reservationsapi/GetAllReservations").then(function (res2) {
                    var takenPhoneIds = res2.data.filter(r => r.eed == null).map(r => r.phoneNumberId);
                    vm.availablePhones = allPhones.filter(p => takenPhoneIds.indexOf(p.id) === -1);
                    
                    var modalInstance = $uibModal.open({
                        templateUrl: "reserveModal.html",
                        controller: "ReserveModalCtrl as vm",
                        resolve: {
                            data: function () { return vm.reserveData; },
                            phones: function () { return vm.availablePhones; }
                        }
                    });

                    modalInstance.result.then(function (result) {
                        if (!result || result.action !== "save") return;
                        $http.post("/api/clientsapi/ReservePhone", {
                            clientId: result.data.clientId,
                            phoneNumberId: result.data.phoneNumberId,
                            bed: result.data.bed
                        }).then(function () {
                            vm.loadAll(); 
                            $rootScope.$broadcast("reservationChanged"); 
                        }).catch(function (err) {
                            console.error("ReservePhone failed:", err);
                        });
                    });
                });
            });
        };

        // -------- Unreserve --------
        vm.openUnreserveModal = function (client) {
            $http.get("/api/clientsapi/GetActiveReservations/" + client.id).then(function (res) {
                if (res.data.length === 0) {
                    $rootScope.$broadcast("dashboardMessage", {
                        text: "This client has no active reservations.",
                        type: "error"
                    });
                    return;
                }
                var modalInstance = $uibModal.open({
                    templateUrl: "unreserveModal.html",
                    controller: "UnreserveModalCtrl as vm",
                    resolve: {
                        reservations: function () { return res.data; },
                        phones: function () { return vm.allPhones; }
                    }
                });

                modalInstance.result.then(function (result) {
                    if (!result || result.action !== "save") return;
                    $http.put("/api/clientsapi/UnreservePhone/" + result.reservationId).then(function () {
                        vm.loadAll(); 
                        $rootScope.$broadcast("reservationChanged");
                    }).catch(function (err) {
                        console.error("UnreservePhone failed:", err);
                    });
                });
            });
        };
         // Listen for changes from other pages (Devices, Phone Numbers, Reservations)
        $rootScope.$on("reservationChanged", function () {
            vm.loadAll();
        });

        vm.loadAll();
    }

    // =========================================================
    // Client Modal Controller
    // =========================================================
    ClientModalCtrl.$inject = ["$uibModalInstance", "client", "isEdit", "types"];
    function ClientModalCtrl($uibModalInstance, client, isEdit, types) {
        var vm = this;
        
        var today = new Date();
        var maxDate = new Date(today.getFullYear() - 18, today.getMonth(), today.getDate());
        maxDate.setDate(maxDate.getDate() - 1);
        vm.maxBirthDate = maxDate.getFullYear() + "-" +
            ("0" + (maxDate.getMonth() + 1)).slice(-2) + "-" +
            ("0" + maxDate.getDate()).slice(-2);

        vm.modalClient = angular.copy(client);
        
        // Force the date to be a Date object if it exists
        if (vm.modalClient.birthDate) {
            vm.modalClient.birthDate = new Date(vm.modalClient.birthDate);
        }

        vm.isEditMode = isEdit;
        vm.modalTitle = isEdit ? "Edit Client" : "Add Client";
        vm.clientTypes = types;
        vm.validationMessage = "";

        if (vm.modalClient.type != null) {
            vm.modalClient.type = parseInt(vm.modalClient.type, 10);
        }

        vm.saveClient = function () {
            var name = vm.modalClient.name ? vm.modalClient.name.trim() : "";
            if (!name) {
                vm.validationMessage = "Client name is required.";
                return;
            }
            if (name.length > 100) {
                vm.validationMessage = "Client name must be 100 characters or fewer.";
                return;
            }

            var type = parseInt(vm.modalClient.type, 10);
            if (type !== 0 && type !== 1) {
                vm.validationMessage = "Select a valid client type.";
                return;
            }

            vm.modalClient.name = name;
            vm.modalClient.type = type;
            if (type === 1) {
                vm.modalClient.birthDate = null;
            } else {
                if (!vm.modalClient.birthDate) {
                    vm.validationMessage = "Birth date is required for individual clients.";
                    return;
                }
                var birthDate = new Date(vm.modalClient.birthDate);
                var adultCutoff = new Date(
                    today.getFullYear() - 18,
                    today.getMonth(),
                    today.getDate());
                if (birthDate >= adultCutoff) {
                    vm.validationMessage = "Individual clients must be older than 18.";
                    return;
                }
            }
            $uibModalInstance.close({ action: "save", client: vm.modalClient });
        };

        vm.cancelModal = function () {
            $uibModalInstance.dismiss("cancel");
        };
    }

    // =========================================================
    // Reserve Modal Controller
    // =========================================================
    ReserveModalCtrl.$inject = ["$uibModalInstance", "data", "phones"];
    function ReserveModalCtrl($uibModalInstance, data, phones) {
        var vm = this;
        vm.data = data;
        vm.phones = phones;
        vm.validationMessage = "";

        vm.save = function () {
            if (!vm.data.phoneNumberId) {
                vm.validationMessage = "Select an available phone number.";
                return;
            }
            if (!vm.data.bed) {
                vm.validationMessage = "Begin date is required.";
                return;
            }
            $uibModalInstance.close({ action: "save", data: vm.data });
        };
        vm.cancel = function () { $uibModalInstance.dismiss("cancel"); };
    }

    // =========================================================
    // Unreserve Modal Controller
    // =========================================================
    UnreserveModalCtrl.$inject = ["$uibModalInstance", "reservations", "phones"];
    function UnreserveModalCtrl($uibModalInstance, reservations, phones) {
        var vm = this;
        vm.reservations = reservations;
        vm.phones = phones;
        vm.selectedReservationId = null;

        vm.getPhoneNumber = function (phoneId) {
            var p = vm.phones.find(function (x) { return x.id === phoneId; });
            return p ? p.number : "(Unknown Phone)";
        };

        vm.save = function () {
            if (!vm.selectedReservationId) return;
            $uibModalInstance.close({ action: "save", reservationId: vm.selectedReservationId });
        };
        vm.cancel = function () { $uibModalInstance.dismiss("cancel"); };
    }
})();