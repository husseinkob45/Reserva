(function () {
    "use strict";

    angular.module("adminApp")
        .controller("ClientsReportCtrl", ClientsReportCtrl);

    ClientsReportCtrl.$inject = ["$http", "$rootScope", "$window"];
    function ClientsReportCtrl($http, $rootScope, $window) {
        var vm = this;
        vm.reportData = [];
        vm.loading = false;
        vm.typeFilter = null;

        vm.fetchFreshData = function () {
            vm.loading = true;
            $http.get("/api/reportsapi/GetClientsReport")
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
            if (vm.typeFilter === null || vm.typeFilter === "") {
                vm.fetchFreshData();
                return;
            }
            var selectedTypeLabel = (vm.typeFilter === 0) ? "Individual" : "Organization";
            vm.loading = true;
            $http.get("/api/reportsapi/GetClientsReport")
                .then(function (res) {
                    vm.reportData = res.data.filter(r => r.clientType === selectedTypeLabel);
                })
                .finally(function () {
                    vm.loading = false;
                });
        };

        vm.exportToCsv = function (data) {
            var headers = data.length ? Object.keys(data[0]) : [];
            var rows = [headers.map(escapeCsvValue).join(",")];

            data.forEach(function (item) {
                rows.push(headers.map(function (header) {
                    return escapeCsvValue(item[header]);
                }).join(","));
            });

            downloadCsv(rows.join("\r\n"), "clients-report.csv");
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
            if (newTab === "clientsreport") {
                vm.fetchFreshData();
            }
        });

        vm.fetchFreshData();
    }
})();