@echo off
set "ROOT=c:\BitirmeTezi\TestFlow"
call "C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvarsall.bat" x64

echo Building tree-sitter...
cd "%ROOT%\node_modules\tree-sitter"
mkdir build 2>nul
npx -y node-gyp@latest rebuild --verbose

echo Building tree-sitter-compat...
cd "%ROOT%\node_modules\tree-sitter-compat"
mkdir build 2>nul
npx -y node-gyp@latest rebuild --verbose

echo Building dolos-parsers...
cd "%ROOT%\node_modules\@dodona\dolos-parsers"
npx -y node-gyp@latest rebuild --verbose
