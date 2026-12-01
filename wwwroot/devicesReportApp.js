(function () {
    "use strict";

    angular.module("adminApp")
        .controller("DevicesReportCtrl", DevicesReportCtrl);

    DevicesReportCtrl.$inject = ["$http", "$rootScope", "$window"];
    function DevicesReportCtrl($http, $rootScope, $window) {
        var vm = this;
        vm.reportData = [];
        vm.allDevices = [];
        vm.loading = false;
        
        vm.deviceFilter = ""; 
        vm.statusFilter = "";

        // We rename this to fetchFreshData to be clear
        vm.fetchFreshData = function () {
            vm.loading = true;
            
            // 1. Get fresh devices for the dropdown
            $http.get("/api/devicesapi/GetAllDevices")
                .then(function (res) {
                    vm.allDevices = res.data;
                    // 2. Get fresh report data
                    return $http.get("/api/reportsapi/GetDevicesReport");
                })
                .then(function (res) {
                    vm.reportData = res.data;
                })
                .catch(function (err) {
                    console.error("Report load failed:", err);
                })
                .finally(function () {
                    vm.loading = false;
                });
        };

        vm.filterGrid = function () {
            vm.loading = true;
            $http.get("/api/reportsapi/GetDevicesReport")
                .then(function (res) {
                    var data = res.data;
                    if (vm.deviceFilter) data = data.filter(r => r.device === vm.deviceFilter);
                    if (vm.statusFilter) data = data.filter(r => r.phoneNumbersStatus === vm.statusFilter);
                    vm.reportData = data;
                })
                .finally(function () { vm.loading = false; });
        };

        vm.exportToCsv = function (data) {
            var headers = data.length ? Object.keys(data[0]) : [];
            var rows = [headers.map(escapeCsvValue).join(",")];

            data.forEach(function (item) {
                rows.push(headers.map(function (header) {
                    return escapeCsvValue(item[header]);
                }).join(","));
            });

            downloadCsv(rows.join("\r\n"), "devices-report.csv");
        };

        function escapeCsvValue(value) {
            var text = value === null || value === undefined ? "" : String(value);
            return "\"" + text.replace(/"/g, "\"\"") + "\"";
        }

        function downloadCsv(csv, filename) {
            var blob = new $window.Blob([csv], { type: "text/csv;charset=utf-8;" });
            var url = $window.URL.createObjectURL(blob);
            var link = $window.document.createElement("a");

            link.href = url;
            link.download = filename;
            $window.document.body.appendChild(link);
            link.click();
            $window.document.body.removeChild(link);
            $window.setTimeout(function () {
                $window.URL.revokeObjectURL(url);
            }, 1000);
        }

        // Listen for the tab change!
        $rootScope.$on("tabChanged", function (event, newTab) {
            if (newTab === "devicesreport") {
                vm.fetchFreshData();
            }
        });

        // Initial load just in case
        vm.fetchFreshData();
    }
})();