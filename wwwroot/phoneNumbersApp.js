(function () {
    "use strict";

    angular.module("adminApp")
        .controller("PhoneNumbersCtrl", PhoneNumbersCtrl)
        .controller("PhoneNumberModalCtrl", PhoneNumberModalCtrl);

    PhoneNumbersCtrl.$inject = ["$http", "$uibModal", "$rootScope"];
    function PhoneNumbersCtrl($http, $uibModal, $rootScope) {
        var vm = this;
        var API = "/api/phonenumbersapi";
        var DEVICES_API = "/api/devicesapi";
        var loadingRequestId = 0;

        vm.phoneNumbers = [];
        vm.devices = [];
        vm.loading = true;
        vm.numberFilter = "";
        vm.deviceFilter = null;

          $rootScope.$on("reservationChanged", function () {
            vm.loadAll();
              vm.loadDevices();
        });

                vm.deletePhone = function (phone) {
                                console.log("Delete button clicked for phone:", phone); // <-- ADD THIS

            if (!confirm("Are you sure you want to delete " + phone.number + "?")) return;
            
            $http.delete("/api/phonenumbersapi/DeletePhoneNumber/" + phone.id)
                .then(function () {
                    vm.loadAll();
                     $rootScope.$broadcast("reservationChanged");
                })
                .catch(function (err) {
                    console.error("DeletePhoneNumber failed:", err);
                });
        };

        // -------- Load All Phone Numbers --------
        vm.loadAll = function () {
            var requestId = ++loadingRequestId;
            vm.loading = true;
            $http.get(API + "/GetAllPhoneNumbers")
                .then(function (res) {
                    vm.phoneNumbers = res.data;
                })
                .catch(function (err) {
                    console.error("GetAllPhoneNumbers failed:", err);
                })
                .finally(function () {
                    if (requestId === loadingRequestId) {
                        vm.loading = false;
                    }
                });
        };

        // -------- Load Devices (for dropdowns) --------
        vm.loadDevices = function () {
            $http.get(DEVICES_API + "/GetAllDevices")
                .then(function (res) {
                    vm.devices = res.data;
                })
                .catch(function (err) {
                    console.error("GetAllDevices failed:", err);
                });
        };
        vm.deviceName = function (deviceId) {
    var id = parseInt(deviceId, 10);
    var d = vm.devices.find(function (x) { return x.id === id; });
    return d ? d.name : "(unknown)";
};

        // -------- Filter (Number + Device) --------
     vm.filterGrid = function (deviceId) {
    var requestId = ++loadingRequestId;
    // If called from the directive, use the passed deviceId
    // Otherwise fall back to vm.deviceFilter (from the normal filter bar)
    var filterValue = (deviceId !== undefined && deviceId !== null)
        ? deviceId
        : vm.deviceFilter;

    vm.loading = true;
    $http.get(API + "/GetFilteredPhoneNumbers", {
        params: {
            number: vm.numberFilter || "",
            deviceId: filterValue
        }
    })
    .then(function (res) {
        vm.phoneNumbers = res.data;
    })
    .catch(function (err) {
        console.error("GetFilteredPhoneNumbers failed:", err);
    })
    .finally(function () {
        if (requestId === loadingRequestId) {
            vm.loading = false;
        }
    });
};
        // -------- Add / Update --------
        vm.isEditMode = false;
        vm.modalTitle = "";
        vm.modalPhone = {};

        vm.openAddModal = function () {
            vm.isEditMode = false;
            vm.modalTitle = "Add Phone Number";
            vm.modalPhone = { id: null, number: "", deviceId: null };
            openModal();
        };

        vm.openEditModal = function (phone) {
            vm.isEditMode = true;
            vm.modalTitle = "Edit Phone Number";
            vm.modalPhone = angular.copy(phone);
            openModal();
        };

        function openModal() {
            var modalInstance = $uibModal.open({
                templateUrl: "phoneNumberModal.html",
                controller: "PhoneNumberModalCtrl as vm",
                resolve: {
                    phone: function () { return vm.modalPhone; },
                    isEdit: function () { return vm.isEditMode; },
                    devices: function () { return vm.devices; }
                }
            });

            modalInstance.result.then(function (result) {
                if (!result || result.action !== "save") return;

                var payload = {
                    id: result.phone.id || 0,
                    number: result.phone.number,
                    deviceId: result.phone.deviceId
                };

                if (vm.isEditMode) {
                    $http.put(API + "/UpdatePhoneNumber/" + result.phone.id, payload)
                        .then(refresh)
                        .catch(function (err) {
                            console.error("UpdatePhoneNumber failed:", err);
                        });
                } else {
                    $http.post(API + "/AddPhoneNumber", payload)
                        .then(refresh)
                        .catch(function (err) {
                            console.error("AddPhoneNumber failed:", err);
                        });
                }
            });

            function refresh() {
                if (vm.numberFilter || vm.deviceFilter != null) vm.filterGrid();
                else vm.loadAll();
                 $rootScope.$broadcast("reservationChanged");
            }
        }

        // Initial load: both devices (for dropdowns) and phone numbers
        vm.loadDevices();
        vm.loadAll();
    }

    // =========================================================
    // Phone Number modal controller
    // =========================================================
    PhoneNumberModalCtrl.$inject = ["$uibModalInstance", "phone", "isEdit", "devices"];
    function PhoneNumberModalCtrl($uibModalInstance, phone, isEdit, devices) {
        var vm = this;
        vm.modalPhone = angular.copy(phone);
        vm.isEditMode = isEdit;
        vm.modalTitle = isEdit ? "Edit Phone Number" : "Add Phone Number";
        vm.devices = devices;
        vm.validationMessage = "";

        vm.savePhone = function () {
            var number = vm.modalPhone.number ? vm.modalPhone.number.trim() : "";
            if (!number) {
                vm.validationMessage = "Phone number is required.";
                return;
            }
            if (!/^\d{8}$/.test(number)) {
                vm.validationMessage = "Enter an 8-digit Lebanese phone number.";
                return;
            }
            if (!vm.modalPhone.deviceId) {
                vm.validationMessage = "Select a device.";
                return;
            }
            vm.modalPhone.number = number;
            $uibModalInstance.close({ action: "save", phone: vm.modalPhone });
        };

        vm.cancelModal = function () {
            $uibModalInstance.dismiss("cancel");
        };
    }
})();