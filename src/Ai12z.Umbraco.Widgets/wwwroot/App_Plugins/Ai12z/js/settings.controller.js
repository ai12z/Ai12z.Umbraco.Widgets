// ai12z settings dashboard — AngularJS controller for the v13 backoffice.
// When the v15 SKU lands this gets rewritten in Lit + TypeScript; the C#
// controller it talks to (/umbraco/backoffice/Ai12z/Settings/{Get,Save}) is
// reusable. See UMBRACO-VERSION-UPGRADE-STRATEGY.md.
(function () {
    "use strict";

    angular.module("umbraco").controller("Ai12z.SettingsController", [
        "$http",
        "notificationsService",
        function ($http, notificationsService) {
            var vm = this;

            // Routes match [PluginController("Ai12z")] + UmbracoAuthorizedJsonController
            // convention. If you rename either side, update both — there's
            // no auto-discovery.
            var GET_URL = "/umbraco/backoffice/Ai12z/Settings/Get";
            var SAVE_URL = "/umbraco/backoffice/Ai12z/Settings/Save";

            vm.loaded = false;
            vm.saving = false;
            vm.justSaved = false;
            vm.error = null;
            vm.model = {
                sync: { endpoint: "", connectorApiKey: "", enabled: false },
                widget: {
                    enabled: false,
                    projectApiKey: "",
                    version: "latest",
                    botConfigId: ""
                }
            };

            vm.save = function () {
                vm.saving = true;
                vm.justSaved = false;
                vm.error = null;
                $http
                    .post(SAVE_URL, vm.model)
                    .then(function () {
                        vm.saving = false;
                        vm.justSaved = true;
                        notificationsService.success(
                            "ai12z",
                            "Settings saved."
                        );
                        // Saved flag clears after a few seconds so it doesn't
                        // linger forever; long enough to be noticed.
                        setTimeout(function () {
                            vm.justSaved = false;
                        }, 4000);
                    })
                    .catch(function (resp) {
                        vm.saving = false;
                        vm.error =
                            "Save failed (" + (resp.status || "?") + "). " +
                            "Check the Umbraco logs for details.";
                        notificationsService.error(
                            "ai12z",
                            "Failed to save settings."
                        );
                    });
            };

            // Initial load — populate the form from the merged effective
            // config (KV overrides + appsettings fallbacks).
            $http
                .get(GET_URL)
                .then(function (resp) {
                    vm.model = resp.data;
                    vm.loaded = true;
                })
                .catch(function (resp) {
                    vm.loaded = true;
                    vm.error =
                        "Couldn't load settings (" +
                        (resp.status || "?") +
                        "). Make sure MapControllers() is registered inside " +
                        "WithEndpoints() before UseWebsiteEndpoints() in " +
                        "Program.cs — see the package README.";
                });
        }
    ]);
})();
