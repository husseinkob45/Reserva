(function () {
    "use strict";

    angular.module("adminApp")
        .directive("deviceSelector", DeviceSelector);

    DeviceSelector.$inject = ["$http"];
    function DeviceSelector($http) {
        return {
            restrict: "E",
            scope: {
                selectedId: "=",
                onChange: "&",
                placeholder: "@"
            },
            templateUrl: "deviceSelectorTemplate.html",
            link: function (scope) {

                // Load all devices once
                $http.get("/api/devicesapi/GetAllDevices")
                    .then(function (res) {
                        scope.devices = res.data;
                    })
                    .catch(function (err) {
                        console.error("deviceSelector: load failed", err);
                    });

                // Called by ng-change when the user picks a different option
               scope.changed = function () {
    if (scope.onChange) {
        scope.onChange({ deviceId: scope.selectedId });
    }
};

                // Optional: expose a getData() method for the parent
                scope.getData = function () {
                    return scope.selectedId;
                };
            }
        };
    }
})();