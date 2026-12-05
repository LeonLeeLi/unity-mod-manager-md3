%global debug_package %{nil}
%global __strip /bin/true
%global __objdump /bin/true
%global _build_id_links none
%global __brp_check_rpaths %{nil}

Name:           unity-mod-manager-md3
Version:        %{pkg_version}
Release:        1%{?dist}
Summary:        Unity Mod Manager (Material Design 3) Installer for Linux
License:        MIT
URL:            https://github.com/LeonLeeLi/unity-mod-manager-md3
AutoReqProv:    no

%description
Material Design 3 desktop installer and mod manager for Unity games,
bundled with the MD3 in-game UnityModManager.dll payload.

%install
rm -rf %{buildroot}
mkdir -p %{buildroot}/opt/unity-mod-manager-md3/Payload
mkdir -p %{buildroot}/usr/bin
mkdir -p %{buildroot}/usr/share/applications
mkdir -p %{buildroot}/usr/share/icons/hicolor/256x256/apps
mkdir -p %{buildroot}/usr/share/icons/hicolor/scalable/apps

install -m 0755 %{src_dir}/UnityModManagerInstaller %{buildroot}/opt/unity-mod-manager-md3/UnityModManagerInstaller
install -m 0644 %{src_dir}/Payload/UnityModManager.dll %{buildroot}/opt/unity-mod-manager-md3/Payload/UnityModManager.dll
ln -sf /opt/unity-mod-manager-md3/UnityModManagerInstaller %{buildroot}/usr/bin/unity-mod-manager-md3
install -m 0644 %{packaging_dir}/unity-mod-manager-md3.desktop %{buildroot}/usr/share/applications/unity-mod-manager-md3.desktop
install -m 0644 %{icon_png} %{buildroot}/usr/share/icons/hicolor/256x256/apps/unity-mod-manager-md3.png
install -m 0644 %{icon_svg} %{buildroot}/usr/share/icons/hicolor/scalable/apps/unity-mod-manager-md3.svg

%files
/opt/unity-mod-manager-md3/UnityModManagerInstaller
/opt/unity-mod-manager-md3/Payload/UnityModManager.dll
/usr/bin/unity-mod-manager-md3
/usr/share/applications/unity-mod-manager-md3.desktop
/usr/share/icons/hicolor/256x256/apps/unity-mod-manager-md3.png
/usr/share/icons/hicolor/scalable/apps/unity-mod-manager-md3.svg
