(function () {
    "use strict";

    // Attach to the existing adminApp module (created in app.js)
    angular.module("adminApp")
        .controller("DevicesCtrl", DevicesCtrl)
        .controller("ModalCtrl", ModalCtrl);

    DevicesCtrl.$inject = ["$http", "$uibModal", "$rootScope"];
    function DevicesCtrl($http, $uibModal, $rootScope) {
        var vm = this;
        var API = "/api/devicesapi";
        var loadingRequestId = 0;

        vm.devices = [];
        vm.loading = true;
        vm.searchTerm = "";

        $rootScope.$on("deviceChanged", function () {
            vm.loadAll();
        });

                vm.deleteDevice = function (device) {
            if (!confirm("Are you sure you want to delete " + device.name + "?")) return;
            
            $http.delete("/api/devicesapi/DeleteDevice/" + device.id)
                .then(function () {
                    vm.loadAll();
                      $rootScope.$broadcast("reservationChanged");
                })
                .catch(function (err) {
                    console.error("DeleteDevice failed:", err);
                });
        };

        // -------- GetAllDevices --------
        vm.loadAll = function () {
            var requestId = ++loadingRequestId;
            vm.loading = true;
            $http.get(API + "/GetAllDevices")
                .then(function (res) {
                    vm.devices = res.data;
                })
                .catch(function (err) {
                    console.error("GetAllDevices failed:", err);
                })
                .finally(function () {
                    if (requestId === loadingRequestId) {
                        vm.loading = false;
                    }
                });
        };

        // -------- GetFilteredDevices --------
        vm.filterGrid = function () {
            var requestId = ++loadingRequestId;
            vm.loading = true;
            $http.get(API + "/GetFilteredDevices", {
                params: { term: vm.searchTerm || "" }
            })
            .then(function (res) {
                vm.devices = res.data;
            })
            .catch(function (err) {
                console.error("GetFilteredDevices failed:", err);
            })
            .finally(function () {
                if (requestId === loadingRequestId) {
                    vm.loading = false;
                }
            });
        };

        $rootScope.$on("dashboardQuickInsight", function (event, insight) {
            if (!insight || insight.type !== "device" || !insight.deviceName) {
                return;
            }

            vm.searchTerm = insight.deviceName;
            vm.filterGrid();
        });

        // -------- Add / Update via Modal --------
        vm.isEditMode = false;
        vm.modalTitle = "";
        vm.modalDevice = {};

        vm.openAddModal = function () {
            vm.isEditMode = false;
            vm.modalTitle = "Add Device";
            vm.modalDevice = { id: null, name: "" };
            openModal();
        };

        vm.openEditModal = function (device) {
            vm.isEditMode = true;
            vm.modalTitle = "Edit Device";
            vm.modalDevice = angular.copy(device);
            openModal();
        };

        function openModal() {
            var modalInstance = $uibModal.open({
                templateUrl: "deviceModal.html",
                controller: "ModalCtrl as vm",
                resolve: {
                    device: function () { return vm.modalDevice; },
                    isEdit: function () { return vm.isEditMode; }
                }
            });

            modalInstance.result.then(function (result) {
                if (!result || result.action !== "save") return;

                if (vm.isEditMode) {
                    $http.put(API + "/UpdateDevice/" + result.device.id, {
                        id: result.device.id,
                        name: result.device.name
                    })
                    .then(refresh)
                    .catch(function (err) {
                        console.error("UpdateDevice failed:", err);
                    });
                } else {
                    $http.post(API + "/AddDevice", {
                        id: 0,
                        name: result.device.name
                    })
                    .then(refresh)
                    .catch(function (err) {
                        console.error("AddDevice failed:", err);
                    });
                }
            });

            function refresh() {
                if (vm.searchTerm) vm.filterGrid();
                else vm.loadAll();
                 $rootScope.$broadcast("reservationChanged");
            }
        }

        vm.loadAll();
    }

    ModalCtrl.$inject = ["$uibModalInstance", "device", "isEdit"];
    function ModalCtrl($uibModalInstance, device, isEdit) {
        var vm = this;
        vm.modalDevice = angular.copy(device);
        vm.isEditMode = isEdit;
        vm.modalTitle = isEdit ? "Edit Device" : "Add Device";
        vm.validationMessage = "";

        vm.saveDevice = function () {
            var name = vm.modalDevice.name ? vm.modalDevice.name.trim() : "";
            if (!name) {
                vm.validationMessage = "Device name is required.";
                return;
            }
            if (name.length > 100) {
                vm.validationMessage = "Device name must be 100 characters or fewer.";
                return;
            }
            vm.modalDevice.name = name;
            $uibModalInstance.close({ action: "save", device: vm.modalDevice });
        };

        vm.cancelModal = function () {
            $uibModalInstance.dismiss("cancel");
        };
    }
})();