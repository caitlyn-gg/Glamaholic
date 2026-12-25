using Dalamud.Plugin.Ipc;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Glamaholic {
    internal class IpcProvider : IDisposable {
        private Plugin Plugin { get; }
        private readonly ICallGateProvider<string> _ipcVersion;
        private readonly ICallGateProvider<Dictionary<Guid, string>> _listPlates;
        private readonly ICallGateProvider<string, bool> _applyImportJson;
        private readonly ICallGateProvider<string, Guid?> _createSavedPlate;
        private readonly ICallGateProvider<Guid, string?> _getSavedPlate;

        internal IpcProvider(Plugin plugin) {
            this.Plugin = plugin;

            _ipcVersion = Service.Interface.GetIpcProvider<string>("Glamaholic.IpcVersion");
            _listPlates = Service.Interface.GetIpcProvider<Dictionary<Guid, string>>("Glamaholic.ListPlates");
            _applyImportJson = Service.Interface.GetIpcProvider<string, bool>("Glamaholic.ApplyImportJson");
            _createSavedPlate = Service.Interface.GetIpcProvider<string, Guid?>("Glamaholic.CreateSavedPlate");
            _getSavedPlate = Service.Interface.GetIpcProvider<Guid, string?>("Glamaholic.GetSavedPlate");

            RegisterFunctions();
        }

        public void Dispose() {
            _ipcVersion.UnregisterFunc();
            _listPlates.UnregisterFunc();
            _applyImportJson.UnregisterFunc();
            _createSavedPlate.UnregisterFunc();
            _getSavedPlate.UnregisterFunc();
        }
        private void RegisterFunctions() {
            _ipcVersion.RegisterFunc(IpcVersion);
            _listPlates.RegisterFunc(ListPlates);
            _applyImportJson.RegisterFunc(ApplyImportJsonPlate);
            _createSavedPlate.RegisterFunc(CreateSavedPlate);
            _getSavedPlate.RegisterFunc(GetSavedPlate);
        }

        private string IpcVersion() {
            return "1.0";
        }

        private Dictionary<Guid, string> ListPlates() {
            var nodes = Plugin.Config.Plates;
            return nodes.Where(n=>n is PlateNode).ToDictionary(node=>node.Id, node => {
                if(node is PlateNode plateNode) {
                    var plate = plateNode.Plate;
                    // todo: may return other info
                }
                return node.Name;
            });
        }

        private bool ApplyImportJsonPlate(string importJson) {
            if (!Util.IsEditingPlate(Service.GameGui)) {
                return false;
            }

            var importPlate = JsonConvert.DeserializeObject<SharedPlate>(importJson);
            if(importPlate == null) {
                return false;
            }

            var plate = importPlate.ToPlate();
            Service.Framework.RunOnFrameworkThread(() => Plugin.Functions.LoadPlate(plate));
            return true;
        }
        private Guid? CreateSavedPlate(string importJson) {
            var importPlate = JsonConvert.DeserializeObject<SharedPlate>(importJson);
            if(importPlate == null) {
                return null;
            }

            var id = Plugin.Config.AddPlate(importPlate.ToPlate());
            Plugin.SaveConfig();
            return id;
        }
        private string? GetSavedPlate(Guid id) {

            var node = Plugin.Config.Plates.Find(n=>n.Id == id);
            if(node == null) {
                return null;
            }
            if(node is not PlateNode platenode) {
                return null;
            }
            var sharedPlate = new SharedPlate(platenode.Plate);

            return JsonConvert.SerializeObject(sharedPlate);
        }

    }
}